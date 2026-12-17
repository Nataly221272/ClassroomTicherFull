using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartUniversity.Science.Api.Configuration;
using SmartUniversity.Science.Api.Data;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Models;
using SmartUniversity.Science.Api.Services.Authors;
using SmartUniversity.Science.Api.Services.Validation;

namespace SmartUniversity.Science.Api.Services.Publications;

public sealed class PublicationService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ScienceDbContext _db;
    private readonly BibliographyRules _rules;

    public PublicationService(ScienceDbContext db, IOptions<BibliographyRules> rules)
    {
        _db = db;
        _rules = rules.Value;
    }

    public async Task<IReadOnlyList<PublicationTypeDto>> TypesAsync(CancellationToken cancellationToken)
    {
        return await _db.PublicationTypes.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .Select(x => new PublicationTypeDto { Id = x.Id, Code = x.Code, Name = x.Name, FieldSet = x.FieldSet })
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<PublicationTypeDto>> AddTypeAsync(Caller caller, CreateTypeRequest request, CancellationToken cancellationToken)
    {
        if (!caller.IsAdministrator)
        {
            return ServiceResult<PublicationTypeDto>.Fail(StatusCodes.Status403Forbidden, "Недостаточно прав", "Справочник видов работ изменяет администратор.");
        }

        var code = BibliographicNormalizer.Clean(request.Code, 64);
        var name = BibliographicNormalizer.Clean(request.Name, 200);
        if (code is null || name is null)
        {
            return ServiceResult<PublicationTypeDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", "Укажите код и название вида работы.");
        }

        if (await _db.PublicationTypes.AnyAsync(x => x.Code == code, cancellationToken))
        {
            return ServiceResult<PublicationTypeDto>.Fail(StatusCodes.Status409Conflict, "Вид уже есть", "Вид работы с таким кодом уже существует.");
        }

        var fieldSet = request.FieldSet is "Article" or "Conference" or "Book" or "Patent" or "Dissertation" or "Preprint" or "Generic"
            ? request.FieldSet
            : "Generic";
        var next = await _db.PublicationTypes.MaxAsync(x => (int?)x.SortOrder, cancellationToken) ?? 0;
        var type = new PublicationType
        {
            Code = code,
            Name = name,
            FieldSet = fieldSet,
            SortOrder = next + 1,
            IsActive = true
        };
        _db.PublicationTypes.Add(type);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<PublicationTypeDto>.Created(new PublicationTypeDto { Id = type.Id, Code = type.Code, Name = type.Name, FieldSet = type.FieldSet });
    }

    public async Task<PublicationPageDto> ListAsync(string teacherId, PublicationQuery query, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var rows = _db.TeacherPublications.AsNoTracking()
            .Include(x => x.Publication).ThenInclude(x => x.PublicationType)
            .Include(x => x.Publication).ThenInclude(x => x.Authors).ThenInclude(x => x.Author)
            .Include(x => x.Publication).ThenInclude(x => x.Journal)
            .Include(x => x.Publication).ThenInclude(x => x.Citations)
            .Include(x => x.Publication).ThenInclude(x => x.Sources)
            .Include(x => x.Publication).ThenInclude(x => x.Indexing)
            .Where(x => x.TeacherId == teacherId);

        if (!query.IncludeArchived)
        {
            rows = rows.Where(x => !x.Publication.IsDeleted);
        }

        if (query.Year is int year)
        {
            rows = rows.Where(x => x.Publication.PublicationYear == year);
        }

        if (query.YearFrom is int from)
        {
            rows = rows.Where(x => x.Publication.PublicationYear >= from);
        }

        if (query.YearTo is int to)
        {
            rows = rows.Where(x => x.Publication.PublicationYear <= to);
        }

        var typeCode = ScienceCodes.PublicationType(query.Type);
        if (typeCode is not null)
        {
            rows = rows.Where(x => x.Publication.PublicationType.Code == typeCode);
        }
        else if (query.Type is not null && int.TryParse(query.Type, out var typeId))
        {
            rows = rows.Where(x => x.Publication.PublicationTypeId == typeId);
        }

        if (!string.IsNullOrWhiteSpace(query.Language))
        {
            var language = query.Language.Trim().ToLower();
            rows = rows.Where(x => x.Publication.Language != null && x.Publication.Language.ToLower() == language);
        }

        var source = ScienceCodes.Source(query.Source);
        if (source is not null)
        {
            rows = rows.Where(x => x.Publication.Sources.Any(item => item.SourceType == source));
        }

        if (query.HasDoi == true)
        {
            rows = rows.Where(x => x.Publication.DoiNormalized != null);
        }
        else if (query.HasDoi == false)
        {
            rows = rows.Where(x => x.Publication.DoiNormalized == null);
        }

        if (query.HasEdn == true)
        {
            rows = rows.Where(x => x.Publication.EdnNormalized != null);
        }
        else if (query.HasEdn == false)
        {
            rows = rows.Where(x => x.Publication.EdnNormalized == null);
        }

        var index = ScienceCodes.Index(query.Index);
        if (index is not null)
        {
            rows = rows.Where(x => x.Publication.Indexing.Any(item => item.IndexType == index && item.Status == "Confirmed"));
        }

        if (query.HasCitations == true)
        {
            rows = rows.Where(x => x.Publication.Citations.Any());
        }
        else if (query.HasCitations == false)
        {
            rows = rows.Where(x => !x.Publication.Citations.Any());
        }

        if (query.IncludeInReports is bool reports)
        {
            rows = rows.Where(x => x.IncludeInReports == reports);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            rows = rows.Where(x =>
                x.Publication.Title.ToLower().Contains(term)
                || (x.Publication.AlternativeTitle != null && x.Publication.AlternativeTitle.ToLower().Contains(term))
                || (x.Publication.Keywords != null && x.Publication.Keywords.ToLower().Contains(term))
                || (x.Publication.Doi != null && x.Publication.Doi.ToLower().Contains(term))
                || (x.Publication.Edn != null && x.Publication.Edn.ToLower().Contains(term))
                || x.Publication.Authors.Any(author => author.Author.FullName.ToLower().Contains(term) || author.Author.ShortName.ToLower().Contains(term))
                || (x.Publication.Journal != null && x.Publication.Journal.Name.ToLower().Contains(term)));
        }

        rows = (query.Sort ?? "year").ToLowerInvariant() switch
        {
            "title" => rows.OrderBy(x => x.Publication.Title),
            "type" => rows.OrderBy(x => x.Publication.PublicationType.Name).ThenByDescending(x => x.Publication.PublicationYear),
            "added" => rows.OrderBy(x => x.AddedAt),
            "yearasc" => rows.OrderBy(x => x.Publication.PublicationYear).ThenBy(x => x.Publication.Title),
            _ => rows.OrderByDescending(x => x.Publication.PublicationYear).ThenBy(x => x.Publication.Title)
        };

        var total = await rows.CountAsync(cancellationToken);
        var items = await rows.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PublicationPageDto
        {
            Page = page,
            PageSize = pageSize,
            Total = total,
            Items = items.Select(PublicationMapper.ToListItem).ToList()
        };
    }

    public async Task<ServiceResult<PublicationDetailsDto>> GetAsync(Caller caller, Guid id, CancellationToken cancellationToken)
    {
        var link = await LoadLinkAsync(caller.Id, id, cancellationToken);
        if (link is null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status404NotFound, "Публикация не найдена", "Этой работы нет в вашем списке.");
        }

        return ServiceResult<PublicationDetailsDto>.Ok(PublicationMapper.ToDetails(link, caller, _rules));
    }

    public async Task<ServiceResult<DuplicateCheckDto>> PreviewAsync(PublicationWriteRequest request, CancellationToken cancellationToken)
    {
        var error = ValidateWrite(request, requireTitle: true);
        if (error is not null)
        {
            return ServiceResult<DuplicateCheckDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", error);
        }

        var records = await LoadRecordsAsync(cancellationToken);
        var match = DuplicateMatcher.Find(QueryFrom(request, null, null), records);
        return ServiceResult<DuplicateCheckDto>.Ok(await ToCheckAsync(match, cancellationToken));
    }

    public async Task<ServiceResult<PublicationDetailsDto>> CreateAsync(Caller caller, PublicationWriteRequest request, CancellationToken cancellationToken)
    {
        var error = ValidateWrite(request, requireTitle: true);
        if (error is not null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", error);
        }

        var type = await ResolveTypeAsync(request, cancellationToken);
        if (type is null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", "Укажите известный вид научной работы.");
        }

        if (request.LinkExistingId is Guid linkId)
        {
            return await LinkAsync(caller, linkId, cancellationToken);
        }

        var records = await LoadRecordsAsync(cancellationToken);
        var match = DuplicateMatcher.Find(QueryFrom(request, null, null), records);
        if (match.Outcome == DuplicateOutcome.Existing)
        {
            return ServiceResult<PublicationDetailsDto>.WithMatch(StatusCodes.Status409Conflict, "Публикация уже есть", match.Reason, await DetailsForMatchAsync(caller, match.PublicationId!.Value, cancellationToken));
        }

        if (match.Outcome == DuplicateOutcome.Conflict || (match.Outcome == DuplicateOutcome.Possible && !request.ConfirmPossibleDuplicate))
        {
            return ServiceResult<PublicationDetailsDto>.WithMatch(StatusCodes.Status409Conflict, "Нужна проверка", match.Reason, Placeholder(match));
        }

        var now = ScienceClock.UtcNow();
        var publication = NewPublication(caller.Id, request, type, now);
        var journalError = await AttachJournalAsync(publication, request.Journal, request.JournalIssn, null, request.Publisher, request.Country, now, cancellationToken);
        if (journalError is not null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", journalError);
        }

        _db.Publications.Add(publication);
        var authorError = await ReplaceAuthorsAsync(publication, request.Authors ?? [], cancellationToken);
        if (authorError is not null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", authorError);
        }

        _db.PublicationSources.Add(new PublicationSource
        {
            Id = Guid.NewGuid(),
            Publication = publication,
            SourceType = ScienceCodes.Manual,
            FirstImportedAt = now,
            LastImportedAt = now
        });
        var link = AddLink(caller.Id, publication, now);
        await _db.SaveChangesAsync(cancellationToken);
        await ReloadAsync(publication, cancellationToken);
        return ServiceResult<PublicationDetailsDto>.Created(PublicationMapper.ToDetails(link, caller, _rules));
    }

    public async Task<ServiceResult<PublicationDetailsDto>> UpdateAsync(Caller caller, Guid id, PublicationWriteRequest request, CancellationToken cancellationToken)
    {
        var error = ValidateWrite(request, requireTitle: true);
        if (error is not null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", error);
        }

        var link = await LoadLinkAsync(caller.Id, id, cancellationToken);
        if (link is null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status404NotFound, "Публикация не найдена", "Этой работы нет в вашем списке.");
        }

        var publication = link.Publication;
        if (!PublicationMapper.CanEdit(publication, caller))
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status403Forbidden, "Недостаточно прав", "Общую библиографическую запись, которая есть в списках нескольких преподавателей, изменяет администратор.");
        }

        var type = await ResolveTypeAsync(request, cancellationToken);
        if (type is null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", "Укажите известный вид научной работы.");
        }

        var doi = BibliographicNormalizer.Doi(request.Doi);
        if (doi is not null && await _db.Publications.AnyAsync(x => x.Id != publication.Id && x.DoiNormalized == doi, cancellationToken))
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status409Conflict, "Конфликт идентификатора", "Такой DOI уже указан у другой публикации. Записи с конфликтующими идентификаторами не объединяются автоматически.");
        }

        var edn = BibliographicNormalizer.Edn(request.Edn);
        if (edn is not null && await _db.Publications.AnyAsync(x => x.Id != publication.Id && x.EdnNormalized == edn, cancellationToken))
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status409Conflict, "Конфликт идентификатора", "Такой EDN уже указан у другой публикации.");
        }

        var previous = new Dictionary<string, string?>();
        var next = new Dictionary<string, string?>();
        var protect = FieldProtection.Read(publication.ProtectedFields);
        Touch(publication, FieldProtection.Title, publication.Title, BibliographicNormalizer.Clean(request.Title, ScienceRules.TitleMax), value => publication.Title = value ?? publication.Title, protect, previous, next);
        Touch(publication, FieldProtection.AlternativeTitle, publication.AlternativeTitle, BibliographicNormalizer.Clean(request.AlternativeTitle, ScienceRules.AlternativeTitleMax), value => publication.AlternativeTitle = value, protect, previous, next);
        if (publication.PublicationTypeId != type.Id)
        {
            previous[FieldProtection.PublicationTypeId] = publication.PublicationTypeId.ToString();
            publication.PublicationTypeId = type.Id;
            publication.PublicationType = type;
            next[FieldProtection.PublicationTypeId] = type.Id.ToString();
            protect.Add(FieldProtection.PublicationTypeId);
        }

        TouchInt(FieldProtection.PublicationYear, publication.PublicationYear, request.Year, value => publication.PublicationYear = value, protect, previous, next);
        TouchDate(publication, request.PublicationDate, protect, previous, next);
        var journalError = await AttachJournalAsync(publication, request.Journal, request.JournalIssn, null, request.Publisher, request.Country, ScienceClock.UtcNow(), cancellationToken, protect, previous, next);
        if (journalError is not null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", journalError);
        }

        Touch(publication, FieldProtection.Publisher, publication.Publisher, BibliographicNormalizer.Clean(request.Publisher, ScienceRules.NameMax), value => publication.Publisher = value, protect, previous, next);
        Touch(publication, FieldProtection.PublicationCity, publication.PublicationCity, BibliographicNormalizer.Clean(request.City, ScienceRules.NameMax), value => publication.PublicationCity = value, protect, previous, next);
        Touch(publication, FieldProtection.Country, publication.Country, BibliographicNormalizer.Clean(request.Country, 120), value => publication.Country = value, protect, previous, next);
        Touch(publication, FieldProtection.Volume, publication.Volume, BibliographicNormalizer.Clean(request.Volume, ScienceRules.ShortMax), value => publication.Volume = value, protect, previous, next);
        Touch(publication, FieldProtection.Issue, publication.Issue, BibliographicNormalizer.Clean(request.Issue, ScienceRules.ShortMax), value => publication.Issue = value, protect, previous, next);
        Touch(publication, FieldProtection.PagesFrom, publication.PagesFrom, BibliographicNormalizer.Clean(request.PagesFrom, 32), value => publication.PagesFrom = value, protect, previous, next);
        Touch(publication, FieldProtection.PagesTo, publication.PagesTo, BibliographicNormalizer.Clean(request.PagesTo, 32), value => publication.PagesTo = value, protect, previous, next);
        TouchInt(FieldProtection.PageCount, publication.PageCount, request.PageCount, value => publication.PageCount = value, protect, previous, next);
        TouchIdentifier(FieldProtection.Doi, publication.Doi, BibliographicNormalizer.Clean(request.Doi, ScienceRules.DoiMax), doi, value => publication.Doi = value, normalized => publication.DoiNormalized = normalized, protect, previous, next);
        TouchIdentifier(FieldProtection.Edn, publication.Edn, BibliographicNormalizer.Clean(request.Edn, ScienceRules.EdnMax), edn, value => publication.Edn = value, normalized => publication.EdnNormalized = normalized, protect, previous, next);
        Touch(publication, FieldProtection.Isbn, publication.Isbn, BibliographicNormalizer.Clean(request.Isbn, ScienceRules.IsbnMax), value => publication.Isbn = value, protect, previous, next);
        Touch(publication, FieldProtection.Issn, publication.Issn, BibliographicNormalizer.Clean(request.Issn, 32), value => publication.Issn = value, protect, previous, next);
        Touch(publication, FieldProtection.Language, publication.Language, BibliographicNormalizer.Clean(request.Language, ScienceRules.LanguageMax), value => publication.Language = value, protect, previous, next);
        Touch(publication, FieldProtection.Abstract, publication.Abstract, BibliographicNormalizer.Clean(request.Abstract, ScienceRules.AbstractMax), value => publication.Abstract = value, protect, previous, next);
        Touch(publication, FieldProtection.Keywords, publication.Keywords, BibliographicNormalizer.Clean(request.Keywords, ScienceRules.KeywordsMax), value => publication.Keywords = value, protect, previous, next);
        Touch(publication, FieldProtection.Url, publication.Url, BibliographicNormalizer.Clean(request.Url, ScienceRules.UrlMax), value => publication.Url = value, protect, previous, next);

        if (request.Authors is not null)
        {
            var before = string.Join("|", publication.Authors.OrderBy(x => x.AuthorOrder).Select(x => x.AuthorId + ":" + x.AuthorOrder));
            var authorError = await ReplaceAuthorsAsync(publication, request.Authors, cancellationToken);
            if (authorError is not null)
            {
                return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", authorError);
            }

            var after = string.Join("|", publication.Authors.OrderBy(x => x.AuthorOrder).Select(x => x.AuthorId + ":" + x.AuthorOrder));
            if (before != after)
            {
                previous[FieldProtection.Authors] = before;
                next[FieldProtection.Authors] = after;
                protect.Add(FieldProtection.Authors);
            }
        }

        publication.ProtectedFields = FieldProtection.Write(protect);
        publication.UpdatedAt = ScienceClock.UtcNow();
        AddHistory(publication, caller.Id, ChangeSources.Manual, previous, next);
        await _db.SaveChangesAsync(cancellationToken);
        await ReloadAsync(publication, cancellationToken);
        return ServiceResult<PublicationDetailsDto>.Ok(PublicationMapper.ToDetails(link, caller, _rules));
    }

    public async Task<ServiceResult<PublicationDetailsDto>> UpdatePersonalAsync(Caller caller, Guid id, PersonalUpdateRequest request, CancellationToken cancellationToken)
    {
        if (!ScienceRules.IsSafeText(request.PersonalComment, ScienceRules.CommentMax))
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", "Личное примечание слишком длинное.");
        }

        var link = await LoadLinkAsync(caller.Id, id, cancellationToken);
        if (link is null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status404NotFound, "Публикация не найдена", "Этой работы нет в вашем списке.");
        }

        link.PersonalComment = BibliographicNormalizer.Clean(request.PersonalComment, ScienceRules.CommentMax);
        link.IsFavorite = request.IsFavorite;
        link.IncludeInReports = request.IncludeInReports;
        link.UpdatedAt = ScienceClock.UtcNow();
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<PublicationDetailsDto>.Ok(PublicationMapper.ToDetails(link, caller, _rules));
    }

    public async Task<ServiceResult<object>> RemoveAsync(string teacherId, Guid id, CancellationToken cancellationToken)
    {
        var link = await _db.TeacherPublications.FirstOrDefaultAsync(x => x.TeacherId == teacherId && x.PublicationId == id, cancellationToken);
        if (link is null)
        {
            return ServiceResult<object>.Fail(StatusCodes.Status404NotFound, "Публикация не найдена", "Этой работы нет в вашем списке.");
        }

        _db.TeacherPublications.Remove(link);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<object>.NoContent();
    }

    public async Task<ServiceResult<PublicationDetailsDto>> ArchiveAsync(Caller caller, Guid id, CancellationToken cancellationToken)
    {
        var link = await LoadLinkAsync(caller.Id, id, cancellationToken);
        if (link is null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status404NotFound, "Публикация не найдена", "Этой работы нет в вашем списке.");
        }

        if (!PublicationMapper.CanEdit(link.Publication, caller))
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status403Forbidden, "Недостаточно прав", "Архивирование общей записи доступно администратору. Из своего списка работу можно исключить отдельно.");
        }

        var protect = FieldProtection.Read(link.Publication.ProtectedFields);
        protect.Add(FieldProtection.IsDeleted);
        link.Publication.IsDeleted = true;
        link.Publication.ProtectedFields = FieldProtection.Write(protect);
        link.Publication.UpdatedAt = ScienceClock.UtcNow();
        AddHistory(link.Publication, caller.Id, ChangeSources.Manual, new Dictionary<string, string?> { [FieldProtection.IsDeleted] = "false" }, new Dictionary<string, string?> { [FieldProtection.IsDeleted] = "true" });
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<PublicationDetailsDto>.Ok(PublicationMapper.ToDetails(link, caller, _rules));
    }

    public async Task<ServiceResult<PublicationDetailsDto>> LinkAsync(Caller caller, Guid id, CancellationToken cancellationToken)
    {
        var publication = await LoadPublicationAsync(id, cancellationToken);
        if (publication is null)
        {
            return ServiceResult<PublicationDetailsDto>.Fail(StatusCodes.Status404NotFound, "Публикация не найдена", "Запись для добавления в список не найдена.");
        }

        var now = ScienceClock.UtcNow();
        var link = publication.Teachers.FirstOrDefault(x => x.TeacherId == caller.Id);
        if (link is null)
        {
            link = AddLink(caller.Id, publication, now);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await ReloadAsync(publication, cancellationToken);
        link = publication.Teachers.First(x => x.TeacherId == caller.Id);
        return ServiceResult<PublicationDetailsDto>.Ok(PublicationMapper.ToDetails(link, caller, _rules));
    }

    public async Task<IReadOnlyList<AuthorDto>> AuthorsAsync(string teacherId, Guid id, CancellationToken cancellationToken)
    {
        var link = await LoadLinkAsync(teacherId, id, cancellationToken);
        return link is null ? [] : PublicationMapper.ToDetails(link, new Caller(teacherId, false), _rules).Authors;
    }

    public async Task<IReadOnlyList<SourceDto>> SourcesAsync(string teacherId, Guid id, CancellationToken cancellationToken)
    {
        var link = await LoadLinkAsync(teacherId, id, cancellationToken);
        return link is null ? [] : PublicationMapper.ToDetails(link, new Caller(teacherId, false), _rules).Sources;
    }

    public async Task<IReadOnlyList<CitationDto>> CitationsAsync(string teacherId, Guid id, CancellationToken cancellationToken)
    {
        var link = await LoadLinkAsync(teacherId, id, cancellationToken);
        return link is null ? [] : PublicationMapper.ToDetails(link, new Caller(teacherId, false), _rules).Citations;
    }

    public async Task<IReadOnlyList<ChangeHistoryDto>> HistoryAsync(string teacherId, Guid id, CancellationToken cancellationToken)
    {
        var link = await LoadLinkAsync(teacherId, id, cancellationToken);
        return link is null ? [] : PublicationMapper.ToDetails(link, new Caller(teacherId, false), _rules).History;
    }

    public async Task<IReadOnlyList<DuplicateCandidateDto>> DuplicatesAsync(Caller caller, CancellationToken cancellationToken)
    {
        var query = _db.DuplicateCandidates.AsNoTracking()
            .Include(x => x.LeftPublication)
            .Include(x => x.RightPublication)
            .Where(x => x.Status == DuplicateStatus.Pending);
        if (!caller.IsAdministrator)
        {
            query = query.Where(x => x.TeacherId == caller.Id);
        }

        var rows = await query.OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
        return rows.Select(ToCandidate).ToList();
    }

    public async Task<ServiceResult<DuplicateCandidateDto>> ResolveAsync(Caller caller, ResolveDuplicateRequest request, CancellationToken cancellationToken)
    {
        var candidate = await _db.DuplicateCandidates
            .Include(x => x.LeftPublication!).ThenInclude(x => x.Authors).ThenInclude(x => x.Author)
            .Include(x => x.LeftPublication!).ThenInclude(x => x.Teachers)
            .Include(x => x.LeftPublication!).ThenInclude(x => x.Sources)
            .Include(x => x.LeftPublication!).ThenInclude(x => x.Citations)
            .Include(x => x.LeftPublication!).ThenInclude(x => x.Indexing)
            .Include(x => x.RightPublication!).ThenInclude(x => x.Authors)
            .Include(x => x.RightPublication!).ThenInclude(x => x.Teachers)
            .Include(x => x.RightPublication!).ThenInclude(x => x.Sources)
            .Include(x => x.RightPublication!).ThenInclude(x => x.Citations)
            .Include(x => x.RightPublication!).ThenInclude(x => x.Indexing)
            .FirstOrDefaultAsync(x => x.Id == request.CandidateId, cancellationToken);
        if (candidate is null || (!caller.IsAdministrator && candidate.TeacherId != caller.Id))
        {
            return ServiceResult<DuplicateCandidateDto>.Fail(StatusCodes.Status404NotFound, "Дубль не найден", "Запись проверки не найдена.");
        }

        if (candidate.Status != DuplicateStatus.Pending)
        {
            return ServiceResult<DuplicateCandidateDto>.Fail(StatusCodes.Status409Conflict, "Уже обработано", "Эта возможная пара уже обработана.");
        }

        var action = (request.Action ?? "").Trim().ToLowerInvariant();
        var now = ScienceClock.UtcNow();
        if (action is "dismiss" or "отклонить")
        {
            candidate.Status = DuplicateStatus.Dismissed;
        }
        else if (action is "link" or "связать")
        {
            if (candidate.LeftPublication is null)
            {
                return ServiceResult<DuplicateCandidateDto>.Fail(StatusCodes.Status400BadRequest, "Нет записи", "Не с чем связывать личный список.");
            }

            if (candidate.LeftPublication.Teachers.All(x => x.TeacherId != candidate.TeacherId))
            {
                AddLink(candidate.TeacherId, candidate.LeftPublication, now);
            }

            candidate.Status = DuplicateStatus.Linked;
        }
        else if (action is "merge" or "объединить")
        {
            if (!caller.IsAdministrator)
            {
                return ServiceResult<DuplicateCandidateDto>.Fail(StatusCodes.Status403Forbidden, "Недостаточно прав", "Объединение общих библиографических записей доступно только администратору.");
            }

            if (candidate.LeftPublication is null || candidate.RightPublication is null)
            {
                return ServiceResult<DuplicateCandidateDto>.Fail(StatusCodes.Status400BadRequest, "Нет второй записи", "Для объединения нужны две сохранённые библиографические записи.");
            }

            Merge(candidate.LeftPublication, candidate.RightPublication, caller.Id, now);
            candidate.Status = DuplicateStatus.Merged;
        }
        else
        {
            return ServiceResult<DuplicateCandidateDto>.Fail(StatusCodes.Status400BadRequest, "Некорректное действие", "Допустимые действия: Link, Dismiss, Merge.");
        }

        candidate.ResolvedAt = now;
        candidate.ResolvedBy = caller.Id;
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<DuplicateCandidateDto>.Ok(ToCandidate(candidate));
    }

    private void Merge(Publication left, Publication right, string userId, DateTime now)
    {
        foreach (var teacher in right.Teachers.ToList())
        {
            if (left.Teachers.All(x => x.TeacherId != teacher.TeacherId))
            {
                teacher.PublicationId = left.Id;
                teacher.Publication = left;
                left.Teachers.Add(teacher);
            }
            else
            {
                _db.TeacherPublications.Remove(teacher);
            }
        }

        foreach (var source in right.Sources.ToList())
        {
            var clash = left.Sources.Any(x => x.SourceType == source.SourceType && x.ExternalId == source.ExternalId && source.ExternalId is not null);
            if (clash)
            {
                _db.PublicationSources.Remove(source);
            }
            else
            {
                source.PublicationId = left.Id;
                source.Publication = left;
                left.Sources.Add(source);
            }
        }

        foreach (var citation in right.Citations.ToList())
        {
            citation.PublicationId = left.Id;
            citation.Publication = left;
            left.Citations.Add(citation);
        }

        foreach (var index in right.Indexing.ToList())
        {
            if (left.Indexing.Any(x => x.IndexType == index.IndexType))
            {
                _db.PublicationIndexing.Remove(index);
            }
            else
            {
                index.PublicationId = left.Id;
                index.Publication = left;
                left.Indexing.Add(index);
            }
        }

        var order = left.Authors.Count == 0 ? 0 : left.Authors.Max(x => x.AuthorOrder);
        foreach (var author in right.Authors.OrderBy(x => x.AuthorOrder).ToList())
        {
            if (left.Authors.Any(x => x.AuthorId == author.AuthorId))
            {
                _db.PublicationAuthors.Remove(author);
                continue;
            }

            order++;
            author.PublicationId = left.Id;
            author.Publication = left;
            author.AuthorOrder = order;
            left.Authors.Add(author);
        }

        right.IsDeleted = true;
        right.UpdatedAt = now;
        left.UpdatedAt = now;
        AddHistory(left, userId, ChangeSources.Merge, new Dictionary<string, string?> { ["mergedFrom"] = right.Id.ToString() }, new Dictionary<string, string?> { ["mergedFrom"] = right.Id.ToString() });
    }

    private async Task<PublicationDetailsDto> DetailsForMatchAsync(Caller caller, Guid id, CancellationToken cancellationToken)
    {
        var publication = await LoadPublicationAsync(id, cancellationToken);
        if (publication is null)
        {
            return Placeholder(new DuplicateMatch(DuplicateOutcome.Existing, id, "", [id]));
        }

        var link = publication.Teachers.FirstOrDefault(x => x.TeacherId == caller.Id) ?? new TeacherPublication { Publication = publication, TeacherId = caller.Id };
        var details = PublicationMapper.ToDetails(link, caller, _rules);
        details.CanEdit = PublicationMapper.CanEdit(publication, caller);
        return details;
    }

    private static PublicationDetailsDto Placeholder(DuplicateMatch match) => new()
    {
        Id = match.PublicationId ?? Guid.Empty,
        Title = match.Reason
    };

    private async Task<DuplicateCheckDto> ToCheckAsync(DuplicateMatch match, CancellationToken cancellationToken)
    {
        string? title = null;
        if (match.PublicationId is Guid id)
        {
            title = await _db.Publications.Where(x => x.Id == id).Select(x => x.Title).FirstOrDefaultAsync(cancellationToken);
        }

        return new DuplicateCheckDto
        {
            Outcome = match.Outcome.ToString(),
            Reason = match.Reason,
            PublicationId = match.PublicationId,
            Title = title,
            RelatedIds = match.RelatedIds.ToList()
        };
    }

    private async Task<List<DuplicateRecord>> LoadRecordsAsync(CancellationToken cancellationToken)
    {
        var publications = await _db.Publications.AsNoTracking()
            .Include(x => x.Authors).ThenInclude(x => x.Author)
            .Include(x => x.Journal)
            .Include(x => x.Sources)
            .ToListAsync(cancellationToken);
        return publications.Select(PublicationMapper.ToRecord).ToList();
    }

    private static DuplicateQuery QueryFrom(PublicationWriteRequest request, string? source, string? externalId)
    {
        var names = (request.Authors ?? []).Select(author => PersonName.Parse(author.FullName, author.LastName, author.FirstName, author.MiddleName, author.ShortName).FullName);
        return new DuplicateQuery(
            BibliographicNormalizer.Doi(request.Doi),
            BibliographicNormalizer.Edn(request.Edn),
            BibliographicNormalizer.Title(request.Title),
            request.Year,
            BibliographicNormalizer.AuthorsKey(names),
            BibliographicNormalizer.Edition(request.Journal, request.Publisher, request.City),
            source,
            externalId);
    }

    private async Task<PublicationType?> ResolveTypeAsync(PublicationWriteRequest request, CancellationToken cancellationToken)
    {
        if (request.PublicationTypeId is int id)
        {
            return await _db.PublicationTypes.FirstOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);
        }

        var code = ScienceCodes.PublicationType(request.PublicationType);
        if (code is null)
        {
            return null;
        }

        return await _db.PublicationTypes.FirstOrDefaultAsync(x => x.Code == code && x.IsActive, cancellationToken);
    }

    private static Publication NewPublication(string teacherId, PublicationWriteRequest request, PublicationType type, DateTime now)
    {
        var doi = BibliographicNormalizer.Doi(request.Doi);
        var edn = BibliographicNormalizer.Edn(request.Edn);
        return new Publication
        {
            Id = Guid.NewGuid(),
            Title = BibliographicNormalizer.Clean(request.Title, ScienceRules.TitleMax) ?? "",
            AlternativeTitle = BibliographicNormalizer.Clean(request.AlternativeTitle, ScienceRules.AlternativeTitleMax),
            PublicationTypeId = type.Id,
            PublicationType = type,
            PublicationYear = request.Year,
            PublicationDate = request.PublicationDate,
            Publisher = BibliographicNormalizer.Clean(request.Publisher, ScienceRules.NameMax),
            PublicationCity = BibliographicNormalizer.Clean(request.City, ScienceRules.NameMax),
            Country = BibliographicNormalizer.Clean(request.Country, 120),
            Volume = BibliographicNormalizer.Clean(request.Volume, ScienceRules.ShortMax),
            Issue = BibliographicNormalizer.Clean(request.Issue, ScienceRules.ShortMax),
            PagesFrom = BibliographicNormalizer.Clean(request.PagesFrom, 32),
            PagesTo = BibliographicNormalizer.Clean(request.PagesTo, 32),
            PageCount = request.PageCount,
            Doi = BibliographicNormalizer.Clean(request.Doi, ScienceRules.DoiMax),
            DoiNormalized = doi,
            Edn = BibliographicNormalizer.Clean(request.Edn, ScienceRules.EdnMax),
            EdnNormalized = edn,
            Isbn = BibliographicNormalizer.Clean(request.Isbn, ScienceRules.IsbnMax),
            Issn = BibliographicNormalizer.Clean(request.Issn, 32),
            Language = BibliographicNormalizer.Clean(request.Language, ScienceRules.LanguageMax),
            Abstract = BibliographicNormalizer.Clean(request.Abstract, ScienceRules.AbstractMax),
            Keywords = BibliographicNormalizer.Clean(request.Keywords, ScienceRules.KeywordsMax),
            Url = BibliographicNormalizer.Clean(request.Url, ScienceRules.UrlMax),
            CreatedByTeacherId = teacherId,
            ProtectedFields = "[]",
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private async Task<string?> AttachJournalAsync(
        Publication publication,
        string? name,
        string? issn,
        string? eissn,
        string? publisher,
        string? country,
        DateTime now,
        CancellationToken cancellationToken,
        HashSet<string>? protect = null,
        Dictionary<string, string?>? previous = null,
        Dictionary<string, string?>? next = null)
    {
        if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(issn) && string.IsNullOrWhiteSpace(eissn))
        {
            return null;
        }

        if (ScienceRules.Url(null) is not null)
        {
            return null;
        }

        if (protect?.Contains(FieldProtection.JournalId) == true)
        {
            return null;
        }

        var journals = await _db.Journals.ToListAsync(cancellationToken);
        var journal = JournalService.Find(journals, name, issn, eissn, publisher, country);
        if (journal is null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Для нового журнала нужно название.";
            }

            journal = JournalService.Create(name, null, issn, eissn, publisher, country, null, now);
            _db.Journals.Add(journal);
        }

        if (publication.JournalId != journal.Id)
        {
            if (previous is not null && next is not null && protect is not null)
            {
                previous[FieldProtection.JournalId] = publication.JournalId?.ToString();
                next[FieldProtection.JournalId] = journal.Id.ToString();
                protect.Add(FieldProtection.JournalId);
            }

            publication.JournalId = journal.Id;
            publication.Journal = journal;
        }

        return null;
    }

    private async Task<string?> ReplaceAuthorsAsync(Publication publication, IReadOnlyList<AuthorInput> inputs, CancellationToken cancellationToken)
    {
        var error = AuthorService.Validate(inputs);
        if (error is not null)
        {
            return error;
        }

        var ordered = inputs.Select((author, index) => (author, index)).OrderBy(x => x.author.AuthorOrder ?? int.MaxValue).ThenBy(x => x.index).ToList();
        var existing = await _db.Authors.ToListAsync(cancellationToken);
        var links = new List<PublicationAuthor>();
        var seen = new HashSet<Guid>();
        var order = 1;
        foreach (var (input, _) in ordered)
        {
            var author = AuthorService.Find(existing, input);
            if (author is null)
            {
                author = AuthorService.Create(input);
                if (author.FullName.Length == 0)
                {
                    return "У автора не заполнено имя.";
                }

                _db.Authors.Add(author);
                existing.Add(author);
            }

            if (!seen.Add(author.Id))
            {
                continue;
            }

            links.Add(new PublicationAuthor
            {
                Id = Guid.NewGuid(),
                Publication = publication,
                PublicationId = publication.Id,
                Author = author,
                AuthorId = author.Id,
                AuthorOrder = order,
                IsCorrespondingAuthor = input.IsCorrespondingAuthor && order == links.Count + 1
            });
            order++;
        }

        foreach (var link in links)
        {
            link.IsCorrespondingAuthor = ordered.Any(x => x.author.IsCorrespondingAuthor && AuthorService.Find([link.Author], x.author)?.Id == link.AuthorId);
        }

        var corresponding = links.Where(x => x.IsCorrespondingAuthor).ToList();
        if (corresponding.Count > 1)
        {
            foreach (var link in corresponding.Skip(1))
            {
                link.IsCorrespondingAuthor = false;
            }
        }

        _db.PublicationAuthors.RemoveRange(publication.Authors);
        publication.Authors.Clear();
        foreach (var link in links)
        {
            publication.Authors.Add(link);
            _db.PublicationAuthors.Add(link);
        }

        return null;
    }

    private TeacherPublication AddLink(string teacherId, Publication publication, DateTime now)
    {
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
        return link;
    }

    private async Task<TeacherPublication?> LoadLinkAsync(string teacherId, Guid id, CancellationToken cancellationToken)
    {
        return await _db.TeacherPublications
            .Include(x => x.Publication).ThenInclude(x => x.PublicationType)
            .Include(x => x.Publication).ThenInclude(x => x.Journal)
            .Include(x => x.Publication).ThenInclude(x => x.Authors).ThenInclude(x => x.Author)
            .Include(x => x.Publication).ThenInclude(x => x.Sources)
            .Include(x => x.Publication).ThenInclude(x => x.Citations)
            .Include(x => x.Publication).ThenInclude(x => x.Indexing)
            .Include(x => x.Publication).ThenInclude(x => x.History)
            .Include(x => x.Publication).ThenInclude(x => x.Teachers)
            .FirstOrDefaultAsync(x => x.TeacherId == teacherId && x.PublicationId == id, cancellationToken);
    }

    private async Task<Publication?> LoadPublicationAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _db.Publications
            .Include(x => x.PublicationType)
            .Include(x => x.Journal)
            .Include(x => x.Authors).ThenInclude(x => x.Author)
            .Include(x => x.Sources)
            .Include(x => x.Citations)
            .Include(x => x.Indexing)
            .Include(x => x.History)
            .Include(x => x.Teachers)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    private async Task ReloadAsync(Publication publication, CancellationToken cancellationToken)
    {
        await _db.Entry(publication).Reference(x => x.PublicationType).LoadAsync(cancellationToken);
        await _db.Entry(publication).Reference(x => x.Journal).LoadAsync(cancellationToken);
        await _db.Entry(publication).Collection(x => x.Authors).Query().Include(x => x.Author).LoadAsync(cancellationToken);
        await _db.Entry(publication).Collection(x => x.Sources).LoadAsync(cancellationToken);
        await _db.Entry(publication).Collection(x => x.Citations).LoadAsync(cancellationToken);
        await _db.Entry(publication).Collection(x => x.Indexing).LoadAsync(cancellationToken);
        await _db.Entry(publication).Collection(x => x.History).LoadAsync(cancellationToken);
        await _db.Entry(publication).Collection(x => x.Teachers).LoadAsync(cancellationToken);
    }

    private void AddHistory(Publication publication, string userId, string source, Dictionary<string, string?> previous, Dictionary<string, string?> next)
    {
        if (next.Count == 0)
        {
            return;
        }

        _db.PublicationChangeHistory.Add(new PublicationChangeHistory
        {
            Id = Guid.NewGuid(),
            Publication = publication,
            PublicationId = publication.Id,
            ChangedBy = userId,
            ChangeSource = source,
            PreviousValues = JsonSerializer.Serialize(previous, Json),
            NewValues = JsonSerializer.Serialize(next, Json),
            ChangedAt = ScienceClock.UtcNow()
        });
    }

    private static void Touch(Publication publication, string field, string? current, string? incoming, Action<string?> assign, HashSet<string> protect, Dictionary<string, string?> previous, Dictionary<string, string?> next)
    {
        if (current == incoming)
        {
            return;
        }

        previous[field] = current;
        next[field] = incoming;
        assign(incoming);
        protect.Add(field);
        _ = publication;
    }

    private static void TouchInt(string field, int? current, int? incoming, Action<int?> assign, HashSet<string> protect, Dictionary<string, string?> previous, Dictionary<string, string?> next)
    {
        if (current == incoming)
        {
            return;
        }

        previous[field] = current?.ToString();
        next[field] = incoming?.ToString();
        assign(incoming);
        protect.Add(field);
    }

    private static void TouchDate(Publication publication, DateOnly? incoming, HashSet<string> protect, Dictionary<string, string?> previous, Dictionary<string, string?> next)
    {
        if (publication.PublicationDate == incoming)
        {
            return;
        }

        previous[FieldProtection.PublicationDate] = publication.PublicationDate?.ToString("yyyy-MM-dd");
        next[FieldProtection.PublicationDate] = incoming?.ToString("yyyy-MM-dd");
        publication.PublicationDate = incoming;
        protect.Add(FieldProtection.PublicationDate);
    }

    private static void TouchIdentifier(string field, string? current, string? incoming, string? normalized, Action<string?> assign, Action<string?> assignNormalized, HashSet<string> protect, Dictionary<string, string?> previous, Dictionary<string, string?> next)
    {
        if (current == incoming)
        {
            return;
        }

        previous[field] = current;
        next[field] = incoming;
        assign(incoming);
        assignNormalized(normalized);
        protect.Add(field);
    }

    private static string? ValidateWrite(PublicationWriteRequest request, bool requireTitle)
    {
        if (requireTitle && string.IsNullOrWhiteSpace(request.Title))
        {
            return "Укажите название работы.";
        }

        if (!ScienceRules.IsSafeText(request.Title, ScienceRules.TitleMax)
            || !ScienceRules.IsSafeText(request.AlternativeTitle, ScienceRules.AlternativeTitleMax)
            || !ScienceRules.IsSafeText(request.Abstract, ScienceRules.AbstractMax)
            || !ScienceRules.IsSafeText(request.Keywords, ScienceRules.KeywordsMax)
            || !ScienceRules.IsSafeText(request.Journal, 500))
        {
            return "Один из текстовых реквизитов слишком длинный или содержит недопустимые символы.";
        }

        if (ScienceRules.Url(request.Url) is string urlError)
        {
            return urlError;
        }

        if (ScienceRules.Year(request.Year) is string yearError)
        {
            return yearError;
        }

        if (ScienceRules.PageCount(request.PageCount) is string pageError)
        {
            return pageError;
        }

        if (request.PublicationTypeId is null && ScienceCodes.PublicationType(request.PublicationType) is null)
        {
            return "Укажите вид научной работы.";
        }

        return AuthorService.Validate(request.Authors);
    }

    private static DuplicateCandidateDto ToCandidate(DuplicateCandidate candidate) => new()
    {
        Id = candidate.Id,
        LeftPublicationId = candidate.LeftPublicationId,
        LeftTitle = candidate.LeftPublication?.Title,
        RightPublicationId = candidate.RightPublicationId,
        RightTitle = candidate.RightPublication?.Title,
        IncomingTitle = PublicationMapper.ReadIncomingTitle(candidate.IncomingJson),
        MatchKind = candidate.MatchKind,
        Reason = candidate.Reason,
        Status = candidate.Status,
        CreatedAt = candidate.CreatedAt
    };
}
