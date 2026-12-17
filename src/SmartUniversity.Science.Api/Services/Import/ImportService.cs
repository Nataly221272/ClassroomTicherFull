using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartUniversity.Science.Api.Configuration;
using SmartUniversity.Science.Api.Data;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Models;
using SmartUniversity.Science.Api.Services.Authors;
using SmartUniversity.Science.Api.Services.Publications;
using SmartUniversity.Science.Api.Services.Validation;

namespace SmartUniversity.Science.Api.Services.Import;

public sealed class ImportService
{
    public const string SchemaVersion = "1.0";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ScienceDbContext _db;
    private readonly ImportGate _gate;
    private readonly ScienceOptions _options;

    public ImportService(ScienceDbContext db, ImportGate gate, IOptions<ScienceOptions> options)
    {
        _db = db;
        _gate = gate;
        _options = options.Value;
    }

    public async Task<ServiceResult<ImportResultDto>> ImportAsync(Caller caller, ImportBatchRequest request, CancellationToken cancellationToken)
    {
        if (!string.Equals(request.SchemaVersion, SchemaVersion, StringComparison.Ordinal))
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, "Некорректный контракт", "Поддерживается schemaVersion 1.0.");
        }

        var batchId = BibliographicNormalizer.Clean(request.ImportBatchId, ScienceRules.BatchIdMax);
        if (batchId is null)
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, "Некорректный контракт", "Укажите importBatchId.");
        }

        var source = ScienceCodes.Source(request.Source);
        if (source is null || source == ScienceCodes.Manual)
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, "Некорректный контракт", "Источник пакета должен быть одним из: eLibrary, ORCID, Crossref, OpenAlex, BibTeX, RIS, Other. Вызов внешних систем не выполняется.");
        }

        var teacherId = string.IsNullOrWhiteSpace(request.TeacherId) ? caller.Id : request.TeacherId.Trim();
        if (!caller.IsAdministrator && !string.Equals(teacherId, caller.Id, StringComparison.Ordinal))
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status403Forbidden, "Недостаточно прав", "Импорт разрешён только в список преподавателя из проверенного токена.");
        }

        if (teacherId.Length > 450)
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", "Идентификатор преподавателя слишком длинный.");
        }

        var items = request.Publications;
        if (items is null)
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, "Некорректный контракт", "Передайте массив publications. Пустой массив допустим, null — нет.");
        }

        if (items.Count > Math.Max(1, _options.MaxImportItems))
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, "Слишком большой пакет", $"В одном пакете не больше {_options.MaxImportItems} публикаций.");
        }

        await using var lease = await _gate.AcquireAsync(ImportGate.Key(teacherId, source, batchId), cancellationToken);
        var existing = await _db.ImportBatches.FirstOrDefaultAsync(
            x => x.TeacherId == teacherId && x.SourceType == source && x.ExternalBatchId == batchId,
            cancellationToken);
        if (existing is not null && existing.Status is ImportStatuses.Completed or ImportStatuses.CompletedWithErrors && existing.ResultJson is not null)
        {
            var stored = JsonSerializer.Deserialize<ImportResultDto>(existing.ResultJson, Json);
            if (stored is not null)
            {
                return ServiceResult<ImportResultDto>.Ok(stored);
            }
        }

        var measuredAt = request.ImportedAt is DateTime imported ? ScienceClock.AsUtc(imported) : ScienceClock.UtcNow();
        var result = new ImportResultDto
        {
            ImportBatchId = batchId,
            Received = items.Count
        };
        var batch = new ImportBatch
        {
            Id = Guid.NewGuid(),
            TeacherId = teacherId,
            ExternalBatchId = batchId,
            SourceType = source,
            ImportedAt = measuredAt,
            Status = ImportStatuses.Processing
        };
        _db.ImportBatches.Add(batch);

        var publications = await _db.Publications
            .Include(x => x.PublicationType)
            .Include(x => x.Authors).ThenInclude(x => x.Author)
            .Include(x => x.Journal)
            .Include(x => x.Sources)
            .Include(x => x.Citations)
            .Include(x => x.Indexing)
            .Include(x => x.Teachers)
            .ToListAsync(cancellationToken);
        var authors = await _db.Authors.ToListAsync(cancellationToken);
        var journals = await _db.Journals.ToListAsync(cancellationToken);
        var types = await _db.PublicationTypes.Where(x => x.IsActive).ToListAsync(cancellationToken);

        foreach (var item in items)
        {
            var error = ValidateItem(item);
            if (error is not null)
            {
                result.ErrorCount++;
                result.Errors.Add(new ImportIssueDto { ExternalId = item.ExternalId, Message = error });
                continue;
            }

            var records = publications.Select(PublicationMapper.ToRecord).ToList();
            var match = DuplicateMatcher.Find(Query(item, source), records);
            if (match.Outcome is DuplicateOutcome.Possible or DuplicateOutcome.Conflict)
            {
                await RememberAsync(teacherId, item, match, measuredAt, cancellationToken);
                result.RequiresReview++;
                result.Reviews.Add(new ImportIssueDto { ExternalId = item.ExternalId, Message = match.Reason });
                continue;
            }

            if (match.Outcome == DuplicateOutcome.New)
            {
                var type = types.First(x => x.Code == ScienceCodes.PublicationType(item.PublicationType));
                var publication = Create(teacherId, item, type, source, measuredAt, authors, journals);
                publications.Add(publication);
                result.Created++;
                continue;
            }

            var existingPublication = publications.First(x => x.Id == match.PublicationId);
            var changed = UpdateExisting(existingPublication, item, source, measuredAt, authors, journals);
            var linked = EnsureLink(existingPublication, teacherId, measuredAt);
            if (changed)
            {
                result.Updated++;
            }
            else if (linked)
            {
                result.Linked++;
            }
            else
            {
                result.Skipped++;
            }
        }

        result.BatchId = batch.Id;
        result.Status = result.ErrorCount > 0 ? ImportStatuses.CompletedWithErrors : ImportStatuses.Completed;
        batch.ReceivedCount = result.Received;
        batch.CreatedCount = result.Created;
        batch.UpdatedCount = result.Updated;
        batch.LinkedCount = result.Linked;
        batch.SkippedCount = result.Skipped;
        batch.RequiresReviewCount = result.RequiresReview;
        batch.ErrorCount = result.ErrorCount;
        batch.Status = result.Status;
        batch.ResultJson = JsonSerializer.Serialize(result, Json);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<ImportResultDto>.Ok(result);
    }

    public async Task<IReadOnlyList<ImportResultDto>> HistoryAsync(string teacherId, CancellationToken cancellationToken)
    {
        var rows = await _db.ImportBatches.AsNoTracking()
            .Where(x => x.TeacherId == teacherId)
            .OrderByDescending(x => x.ImportedAt)
            .ToListAsync(cancellationToken);
        return rows.Select(row => row.ResultJson is null
            ? new ImportResultDto
            {
                ImportBatchId = row.ExternalBatchId,
                BatchId = row.Id,
                Received = row.ReceivedCount,
                Created = row.CreatedCount,
                Updated = row.UpdatedCount,
                Linked = row.LinkedCount,
                Skipped = row.SkippedCount,
                RequiresReview = row.RequiresReviewCount,
                ErrorCount = row.ErrorCount,
                Status = row.Status
            }
            : JsonSerializer.Deserialize<ImportResultDto>(row.ResultJson, Json) ?? new ImportResultDto { ImportBatchId = row.ExternalBatchId, Status = row.Status }).ToList();
    }

    private Publication Create(string teacherId, ImportPublicationDto item, PublicationType type, string source, DateTime now, List<Author> authors, List<Journal> journals)
    {
        var doi = BibliographicNormalizer.Doi(item.Doi);
        var edn = BibliographicNormalizer.Edn(item.Edn);
        var publication = new Publication
        {
            Id = Guid.NewGuid(),
            Title = BibliographicNormalizer.Clean(item.Title, ScienceRules.TitleMax) ?? "",
            AlternativeTitle = BibliographicNormalizer.Clean(item.AlternativeTitle, ScienceRules.AlternativeTitleMax),
            PublicationType = type,
            PublicationTypeId = type.Id,
            PublicationYear = item.Year,
            PublicationDate = item.PublicationDate,
            Publisher = BibliographicNormalizer.Clean(item.Publisher, ScienceRules.NameMax),
            PublicationCity = BibliographicNormalizer.Clean(item.City, ScienceRules.NameMax),
            Country = BibliographicNormalizer.Clean(item.Country, 120),
            Volume = BibliographicNormalizer.Clean(item.Volume, ScienceRules.ShortMax),
            Issue = BibliographicNormalizer.Clean(item.Issue, ScienceRules.ShortMax),
            PagesFrom = BibliographicNormalizer.Clean(item.PagesFrom, 32),
            PagesTo = BibliographicNormalizer.Clean(item.PagesTo, 32),
            PageCount = item.PageCount,
            Doi = BibliographicNormalizer.Clean(item.Doi, ScienceRules.DoiMax),
            DoiNormalized = doi,
            Edn = BibliographicNormalizer.Clean(item.Edn, ScienceRules.EdnMax),
            EdnNormalized = edn,
            Isbn = BibliographicNormalizer.Clean(item.Isbn, ScienceRules.IsbnMax),
            Issn = BibliographicNormalizer.Clean(item.Issn, 32),
            Language = BibliographicNormalizer.Clean(item.Language, ScienceRules.LanguageMax),
            Abstract = BibliographicNormalizer.Clean(item.Abstract, ScienceRules.AbstractMax),
            Keywords = BibliographicNormalizer.Clean(item.Keywords, ScienceRules.KeywordsMax),
            Url = BibliographicNormalizer.Clean(item.Url, ScienceRules.UrlMax),
            CreatedByTeacherId = teacherId,
            ProtectedFields = "[]",
            CreatedAt = now,
            UpdatedAt = now
        };
        AttachJournal(publication, item, journals, now, force: true);
        ReplaceAuthors(publication, item.Authors, authors);
        AddCitation(publication, item.CitationCount, source, now);
        ReplaceIndexing(publication, item.Indexing, source, now);
        AddSource(publication, item, source, now);
        EnsureLink(publication, teacherId, now);
        _db.Publications.Add(publication);
        return publication;
    }

    private bool UpdateExisting(Publication publication, ImportPublicationDto item, string source, DateTime now, List<Author> authors, List<Journal> journals)
    {
        var protect = FieldProtection.Read(publication.ProtectedFields);
        var previous = new Dictionary<string, string?>();
        var next = new Dictionary<string, string?>();
        var changed = false;
        changed |= Set(publication, FieldProtection.Title, publication.Title, BibliographicNormalizer.Clean(item.Title, ScienceRules.TitleMax), value => publication.Title = value ?? publication.Title, protect, previous, next);
        changed |= Set(publication, FieldProtection.AlternativeTitle, publication.AlternativeTitle, BibliographicNormalizer.Clean(item.AlternativeTitle, ScienceRules.AlternativeTitleMax), value => publication.AlternativeTitle = value, protect, previous, next);
        var typeCode = ScienceCodes.PublicationType(item.PublicationType);
        if (typeCode is not null && publication.PublicationType.Code != typeCode && !protect.Contains(FieldProtection.PublicationTypeId))
        {
            var type = _db.PublicationTypes.Local.FirstOrDefault(x => x.Code == typeCode) ?? publication.PublicationType;
            if (type.Code == typeCode)
            {
                previous[FieldProtection.PublicationTypeId] = publication.PublicationTypeId.ToString();
                publication.PublicationTypeId = type.Id;
                publication.PublicationType = type;
                next[FieldProtection.PublicationTypeId] = type.Id.ToString();
                changed = true;
            }
        }

        changed |= SetInt(FieldProtection.PublicationYear, publication.PublicationYear, item.Year, value => publication.PublicationYear = value, protect, previous, next);
        if (item.PublicationDate is DateOnly date && publication.PublicationDate != date && !protect.Contains(FieldProtection.PublicationDate))
        {
            previous[FieldProtection.PublicationDate] = publication.PublicationDate?.ToString("yyyy-MM-dd");
            publication.PublicationDate = date;
            next[FieldProtection.PublicationDate] = date.ToString("yyyy-MM-dd");
            changed = true;
        }

        if (!protect.Contains(FieldProtection.JournalId))
        {
            var before = publication.JournalId;
            AttachJournal(publication, item, journals, now, force: false);
            if (before != publication.JournalId)
            {
                previous[FieldProtection.JournalId] = before?.ToString();
                next[FieldProtection.JournalId] = publication.JournalId?.ToString();
                changed = true;
            }
        }

        changed |= Set(publication, FieldProtection.Publisher, publication.Publisher, BibliographicNormalizer.Clean(item.Publisher, ScienceRules.NameMax), value => publication.Publisher = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.PublicationCity, publication.PublicationCity, BibliographicNormalizer.Clean(item.City, ScienceRules.NameMax), value => publication.PublicationCity = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Country, publication.Country, BibliographicNormalizer.Clean(item.Country, 120), value => publication.Country = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Volume, publication.Volume, BibliographicNormalizer.Clean(item.Volume, ScienceRules.ShortMax), value => publication.Volume = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Issue, publication.Issue, BibliographicNormalizer.Clean(item.Issue, ScienceRules.ShortMax), value => publication.Issue = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.PagesFrom, publication.PagesFrom, BibliographicNormalizer.Clean(item.PagesFrom, 32), value => publication.PagesFrom = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.PagesTo, publication.PagesTo, BibliographicNormalizer.Clean(item.PagesTo, 32), value => publication.PagesTo = value, protect, previous, next);
        changed |= SetInt(FieldProtection.PageCount, publication.PageCount, item.PageCount, value => publication.PageCount = value, protect, previous, next);
        var doi = BibliographicNormalizer.Doi(item.Doi);
        var edn = BibliographicNormalizer.Edn(item.Edn);
        changed |= SetIdentifier(FieldProtection.Doi, publication.Doi, publication.DoiNormalized, BibliographicNormalizer.Clean(item.Doi, ScienceRules.DoiMax), doi, value => publication.Doi = value, value => publication.DoiNormalized = value, protect, previous, next);
        changed |= SetIdentifier(FieldProtection.Edn, publication.Edn, publication.EdnNormalized, BibliographicNormalizer.Clean(item.Edn, ScienceRules.EdnMax), edn, value => publication.Edn = value, value => publication.EdnNormalized = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Isbn, publication.Isbn, BibliographicNormalizer.Clean(item.Isbn, ScienceRules.IsbnMax), value => publication.Isbn = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Issn, publication.Issn, BibliographicNormalizer.Clean(item.Issn, 32), value => publication.Issn = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Language, publication.Language, BibliographicNormalizer.Clean(item.Language, ScienceRules.LanguageMax), value => publication.Language = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Abstract, publication.Abstract, BibliographicNormalizer.Clean(item.Abstract, ScienceRules.AbstractMax), value => publication.Abstract = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Keywords, publication.Keywords, BibliographicNormalizer.Clean(item.Keywords, ScienceRules.KeywordsMax), value => publication.Keywords = value, protect, previous, next);
        changed |= Set(publication, FieldProtection.Url, publication.Url, BibliographicNormalizer.Clean(item.Url, ScienceRules.UrlMax), value => publication.Url = value, protect, previous, next);

        if (!protect.Contains(FieldProtection.Authors) && item.Authors is { Count: > 0 })
        {
            var before = string.Join("|", publication.Authors.OrderBy(x => x.AuthorOrder).Select(x => x.AuthorId));
            ReplaceAuthors(publication, item.Authors, authors);
            var after = string.Join("|", publication.Authors.OrderBy(x => x.AuthorOrder).Select(x => x.AuthorId));
            if (before != after)
            {
                previous[FieldProtection.Authors] = before;
                next[FieldProtection.Authors] = after;
                changed = true;
            }
        }

        if (AddCitation(publication, item.CitationCount, source, now))
        {
            changed = true;
        }

        if (ReplaceIndexing(publication, item.Indexing, source, now))
        {
            changed = true;
        }

        AddSource(publication, item, source, now);
        if (changed)
        {
            publication.UpdatedAt = now;
            _db.PublicationChangeHistory.Add(new PublicationChangeHistory
            {
                Id = Guid.NewGuid(),
                Publication = publication,
                PublicationId = publication.Id,
                ChangedBy = source,
                ChangeSource = ChangeSources.Import,
                PreviousValues = JsonSerializer.Serialize(previous, Json),
                NewValues = JsonSerializer.Serialize(next, Json),
                ChangedAt = now
            });
        }

        return changed;
    }

    private bool EnsureLink(Publication publication, string teacherId, DateTime now)
    {
        if (publication.Teachers.Any(x => x.TeacherId == teacherId))
        {
            return false;
        }

        var link = new TeacherPublication
        {
            Id = Guid.NewGuid(),
            TeacherId = teacherId,
            Publication = publication,
            PublicationId = publication.Id,
            IncludeInReports = true,
            AddedAt = now,
            UpdatedAt = now
        };
        publication.Teachers.Add(link);
        _db.TeacherPublications.Add(link);
        return true;
    }

    private void AttachJournal(Publication publication, ImportPublicationDto item, List<Journal> journals, DateTime now, bool force)
    {
        if (string.IsNullOrWhiteSpace(item.Journal) && string.IsNullOrWhiteSpace(item.JournalIssn))
        {
            return;
        }

        var journal = JournalService.Find(journals, item.Journal, item.JournalIssn, null, item.Publisher, item.Country);
        if (journal is null)
        {
            if (string.IsNullOrWhiteSpace(item.Journal))
            {
                return;
            }

            journal = JournalService.Create(item.Journal, null, item.JournalIssn, null, item.Publisher, item.Country, null, now);
            journals.Add(journal);
            _db.Journals.Add(journal);
        }

        if (force || publication.JournalId != journal.Id)
        {
            publication.Journal = journal;
            publication.JournalId = journal.Id;
        }
    }

    private void ReplaceAuthors(Publication publication, List<ImportAuthorDto>? inputs, List<Author> authors)
    {
        if (inputs is null || inputs.Count == 0)
        {
            return;
        }

        var ordered = inputs.Select((author, index) => (author, index)).OrderBy(x => x.author.AuthorOrder ?? int.MaxValue).ThenBy(x => x.index).ToList();
        _db.PublicationAuthors.RemoveRange(publication.Authors);
        publication.Authors.Clear();
        var seen = new HashSet<Guid>();
        var order = 1;
        foreach (var (input, _) in ordered)
        {
            var person = PersonName.Parse(input.FullName, input.LastName, input.FirstName, input.MiddleName, null);
            var orcid = BibliographicNormalizer.Orcid(input.Orcid);
            var author = AuthorService.Find(authors, person, orcid, Null(input.ElibraryAuthorId), Null(input.SpinCode));
            if (author is null)
            {
                author = AuthorService.Create(person, orcid, Null(input.ElibraryAuthorId), Null(input.SpinCode), null, input.Affiliation);
                authors.Add(author);
                _db.Authors.Add(author);
            }

            if (!seen.Add(author.Id))
            {
                continue;
            }

            var link = new PublicationAuthor
            {
                Id = Guid.NewGuid(),
                Publication = publication,
                PublicationId = publication.Id,
                Author = author,
                AuthorId = author.Id,
                AuthorOrder = order++,
                IsCorrespondingAuthor = input.IsCorrespondingAuthor
            };
            publication.Authors.Add(link);
            _db.PublicationAuthors.Add(link);
        }
    }

    private bool AddCitation(Publication publication, int? count, string source, DateTime measuredAt)
    {
        if (count is not int value)
        {
            return false;
        }

        var latest = publication.Citations.Where(x => x.SourceType == source).OrderByDescending(x => x.MeasuredAt).FirstOrDefault();
        if (latest is not null && latest.CitationCount == value)
        {
            return false;
        }

        var row = new CitationHistory
        {
            Id = Guid.NewGuid(),
            Publication = publication,
            PublicationId = publication.Id,
            SourceType = source,
            CitationCount = value,
            MeasuredAt = measuredAt
        };
        publication.Citations.Add(row);
        _db.CitationHistory.Add(row);
        return true;
    }

    private bool ReplaceIndexing(Publication publication, List<ImportIndexingDto>? indexing, string source, DateTime measuredAt)
    {
        if (indexing is null || indexing.Count == 0)
        {
            return false;
        }

        var changed = false;
        foreach (var entry in indexing)
        {
            var type = ScienceCodes.Index(entry.Type);
            var status = ScienceCodes.IndexStatus(entry.Status);
            if (type is null || status is null)
            {
                continue;
            }

            var current = publication.Indexing.FirstOrDefault(x => x.IndexType == type);
            var comment = BibliographicNormalizer.Clean(entry.Comment, 1000);
            if (current is null)
            {
                var row = new PublicationIndexing
                {
                    Id = Guid.NewGuid(),
                    Publication = publication,
                    PublicationId = publication.Id,
                    IndexType = type,
                    Status = status,
                    Source = BibliographicNormalizer.Clean(entry.Source, 120) ?? source,
                    Comment = comment,
                    VerifiedAt = status == "Unknown" ? null : measuredAt
                };
                publication.Indexing.Add(row);
                _db.PublicationIndexing.Add(row);
                changed = true;
            }
            else if (current.Status != status || current.Comment != comment)
            {
                current.Status = status;
                current.Comment = comment;
                current.Source = BibliographicNormalizer.Clean(entry.Source, 120) ?? current.Source;
                current.VerifiedAt = status == "Unknown" ? current.VerifiedAt : measuredAt;
                changed = true;
            }
        }

        return changed;
    }

    private void AddSource(Publication publication, ImportPublicationDto item, string source, DateTime now)
    {
        var externalId = BibliographicNormalizer.Clean(item.ExternalId, 200);
        var current = publication.Sources.FirstOrDefault(x => x.SourceType == source && x.ExternalId == externalId);
        var payload = JsonSerializer.Serialize(item, Json);
        if (current is null)
        {
            var row = new PublicationSource
            {
                Id = Guid.NewGuid(),
                Publication = publication,
                PublicationId = publication.Id,
                SourceType = source,
                ExternalId = externalId,
                ExternalUrl = BibliographicNormalizer.Clean(item.Url, ScienceRules.UrlMax),
                FirstImportedAt = now,
                LastImportedAt = now,
                SourceData = payload
            };
            publication.Sources.Add(row);
            _db.PublicationSources.Add(row);
            return;
        }

        current.LastImportedAt = now;
        current.SourceData = payload;
        if (current.ExternalUrl is null)
        {
            current.ExternalUrl = BibliographicNormalizer.Clean(item.Url, ScienceRules.UrlMax);
        }
    }

    private async Task RememberAsync(string teacherId, ImportPublicationDto item, DuplicateMatch match, DateTime now, CancellationToken cancellationToken)
    {
        var externalId = BibliographicNormalizer.Clean(item.ExternalId, 200);
        var exists = _db.DuplicateCandidates.Local.Any(x => x.TeacherId == teacherId && x.Status == DuplicateStatus.Pending && x.LeftPublicationId == match.PublicationId && x.ExternalId == externalId)
                     || await _db.DuplicateCandidates.AnyAsync(x => x.TeacherId == teacherId && x.Status == DuplicateStatus.Pending && x.LeftPublicationId == match.PublicationId && x.ExternalId == externalId, cancellationToken);
        if (exists)
        {
            return;
        }

        _db.DuplicateCandidates.Add(new DuplicateCandidate
        {
            Id = Guid.NewGuid(),
            TeacherId = teacherId,
            LeftPublicationId = match.PublicationId,
            RightPublicationId = match.RelatedIds.FirstOrDefault(id => id != match.PublicationId) is Guid other && other != Guid.Empty ? other : null,
            ExternalId = externalId,
            IncomingJson = JsonSerializer.Serialize(item, Json),
            MatchKind = match.Outcome.ToString(),
            Reason = match.Reason,
            Status = DuplicateStatus.Pending,
            CreatedAt = now
        });
    }

    private static DuplicateQuery Query(ImportPublicationDto item, string source)
    {
        var names = (item.Authors ?? []).Select(author => PersonName.Parse(author.FullName, author.LastName, author.FirstName, author.MiddleName, null).FullName);
        return new DuplicateQuery(
            BibliographicNormalizer.Doi(item.Doi),
            BibliographicNormalizer.Edn(item.Edn),
            BibliographicNormalizer.Title(item.Title),
            item.Year,
            BibliographicNormalizer.AuthorsKey(names),
            BibliographicNormalizer.Edition(item.Journal, item.Publisher, item.City),
            source,
            BibliographicNormalizer.Clean(item.ExternalId, 200));
    }

    private static string? ValidateItem(ImportPublicationDto item)
    {
        if (string.IsNullOrWhiteSpace(item.Title))
        {
            return "Не заполнено название.";
        }

        if (ScienceCodes.PublicationType(item.PublicationType) is null)
        {
            return "Неизвестный вид публикации.";
        }

        if (!ScienceRules.IsSafeText(item.Title, ScienceRules.TitleMax) || !ScienceRules.IsSafeText(item.Abstract, ScienceRules.AbstractMax))
        {
            return "Текст публикации превышает допустимую длину.";
        }

        if (ScienceRules.Year(item.Year) is string yearError)
        {
            return yearError;
        }

        if (ScienceRules.PageCount(item.PageCount) is string pageError)
        {
            return pageError;
        }

        if (ScienceRules.Citation(item.CitationCount) is string citationError)
        {
            return citationError;
        }

        if (ScienceRules.Url(item.Url) is string urlError)
        {
            return urlError;
        }

        if (item.Authors is { Count: > ScienceRules.AuthorsMax })
        {
            return "Слишком много авторов.";
        }

        if (item.Authors is not null && item.Authors.Any(author => string.IsNullOrWhiteSpace(author.FullName) && string.IsNullOrWhiteSpace(author.LastName)))
        {
            return "У автора не заполнено имя.";
        }

        if (item.Indexing is not null && item.Indexing.Any(entry => ScienceCodes.Index(entry.Type) is null || ScienceCodes.IndexStatus(entry.Status) is null))
        {
            return "Неизвестная категория или статус индексации. Наличие DOI само по себе индексацию не подтверждает.";
        }

        return null;
    }

    private static bool Set(Publication publication, string field, string? current, string? incoming, Action<string?> assign, HashSet<string> protect, Dictionary<string, string?> previous, Dictionary<string, string?> next)
    {
        if (incoming is null || protect.Contains(field) || current == incoming)
        {
            return false;
        }

        previous[field] = current;
        next[field] = incoming;
        assign(incoming);
        _ = publication;
        return true;
    }

    private static bool SetInt(string field, int? current, int? incoming, Action<int?> assign, HashSet<string> protect, Dictionary<string, string?> previous, Dictionary<string, string?> next)
    {
        if (incoming is null || protect.Contains(field) || current == incoming)
        {
            return false;
        }

        previous[field] = current?.ToString();
        next[field] = incoming.Value.ToString();
        assign(incoming);
        return true;
    }

    private static bool SetIdentifier(string field, string? current, string? currentNormalized, string? incoming, string? normalized, Action<string?> assign, Action<string?> assignNormalized, HashSet<string> protect, Dictionary<string, string?> previous, Dictionary<string, string?> next)
    {
        if (incoming is null || protect.Contains(field) || currentNormalized == normalized)
        {
            return false;
        }

        previous[field] = current;
        next[field] = incoming;
        assign(incoming);
        assignNormalized(normalized);
        return true;
    }

    private static string? Null(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
