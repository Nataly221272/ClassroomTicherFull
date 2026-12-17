using System.Text.Json;
using SmartUniversity.Science.Api.Configuration;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Models;

namespace SmartUniversity.Science.Api.Services.Publications;

public static class PublicationMapper
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static PublicationListItemDto ToListItem(TeacherPublication link)
    {
        var publication = link.Publication;
        var citation = LatestCitation(publication);
        return new PublicationListItemDto
        {
            Id = publication.Id,
            Title = publication.Title,
            Year = publication.PublicationYear,
            TypeCode = publication.PublicationType.Code,
            TypeName = publication.PublicationType.Name,
            Authors = string.Join(", ", publication.Authors.OrderBy(x => x.AuthorOrder).Select(x => x.Author.ShortName)),
            Journal = publication.Journal?.Name,
            CitationCount = citation.Count,
            CitationSource = citation.Source,
            SourceLabel = PrimarySource(publication),
            Doi = publication.Doi,
            Edn = publication.Edn,
            IsFavorite = link.IsFavorite,
            IncludeInReports = link.IncludeInReports,
            IsDeleted = publication.IsDeleted
        };
    }

    public static PublicationDetailsDto ToDetails(TeacherPublication link, Caller caller, BibliographyRules rules)
    {
        var publication = link.Publication;
        var citation = LatestCitation(publication);
        var work = ToWork(publication);
        return new PublicationDetailsDto
        {
            Id = publication.Id,
            Title = publication.Title,
            AlternativeTitle = publication.AlternativeTitle,
            TypeCode = publication.PublicationType.Code,
            TypeName = publication.PublicationType.Name,
            FieldSet = publication.PublicationType.FieldSet,
            Year = publication.PublicationYear,
            PublicationDate = publication.PublicationDate,
            Journal = publication.Journal?.Name,
            Publisher = publication.Publisher,
            City = publication.PublicationCity,
            Country = publication.Country,
            Volume = publication.Volume,
            Issue = publication.Issue,
            PagesFrom = publication.PagesFrom,
            PagesTo = publication.PagesTo,
            PageCount = publication.PageCount,
            Doi = publication.Doi,
            Edn = publication.Edn,
            Isbn = publication.Isbn,
            Issn = publication.Issn,
            Language = publication.Language,
            Abstract = publication.Abstract,
            Keywords = publication.Keywords,
            Url = publication.Url,
            IsDeleted = publication.IsDeleted,
            IsFavorite = link.IsFavorite,
            IncludeInReports = link.IncludeInReports,
            PersonalComment = link.PersonalComment,
            CanEdit = CanEdit(publication, caller),
            Bibliography = BibliographyFormatter.Format(work, rules),
            CitationCount = citation.Count,
            CitationSource = citation.Source,
            SourceLabel = PrimarySource(publication),
            CreatedAt = publication.CreatedAt,
            UpdatedAt = publication.UpdatedAt,
            Authors = publication.Authors.OrderBy(x => x.AuthorOrder).Select(ToAuthor).ToList(),
            Sources = publication.Sources.OrderBy(x => x.SourceType).Select(ToSource).ToList(),
            Citations = publication.Citations.OrderByDescending(x => x.MeasuredAt).Select(ToCitation).ToList(),
            Indexing = publication.Indexing.OrderBy(x => x.IndexType).Select(ToIndexing).ToList(),
            History = publication.History.OrderByDescending(x => x.ChangedAt).Take(50).Select(ToHistory).ToList()
        };
    }

    public static BibliographyWork ToWork(Publication publication) => new()
    {
        TypeCode = publication.PublicationType.Code,
        Title = publication.Title,
        Authors = publication.Authors.OrderBy(x => x.AuthorOrder).Select(x => new AuthorLine
        {
            Heading = x.Author.ShortName,
            Responsibility = PersonName.Parse(x.Author.FullName, x.Author.LastName, x.Author.FirstName, x.Author.MiddleName, null).Responsibility
        }).ToList(),
        Journal = publication.Journal?.Name,
        Publisher = publication.Publisher,
        City = publication.PublicationCity,
        Year = publication.PublicationYear,
        Volume = publication.Volume,
        Issue = publication.Issue,
        PagesFrom = publication.PagesFrom,
        PagesTo = publication.PagesTo,
        PageCount = publication.PageCount,
        Isbn = publication.Isbn,
        Doi = publication.Doi
    };

    public static DuplicateRecord ToRecord(Publication publication) => new(
        publication.Id,
        publication.DoiNormalized,
        publication.EdnNormalized,
        BibliographicNormalizer.Title(publication.Title),
        publication.PublicationYear,
        BibliographicNormalizer.AuthorsKey(publication.Authors.OrderBy(x => x.AuthorOrder).Select(x => x.Author.FullName)),
        BibliographicNormalizer.Edition(publication.Journal?.Name, publication.Publisher, publication.PublicationCity),
        publication.Sources.Where(x => !string.IsNullOrEmpty(x.ExternalId)).Select(x => new SourceKey(x.SourceType, x.ExternalId!)).ToList());

    public static bool CanEdit(Publication publication, Caller caller)
    {
        if (caller.IsAdministrator)
        {
            return true;
        }

        var teachers = publication.Teachers.Select(x => x.TeacherId).Distinct(StringComparer.Ordinal).ToList();
        return teachers.Count <= 1 && teachers.Contains(caller.Id, StringComparer.Ordinal);
    }

    public static (int? Count, string? Source) LatestCitation(Publication publication)
    {
        var latest = publication.Citations.OrderByDescending(x => x.MeasuredAt).ThenByDescending(x => x.Id).FirstOrDefault();
        return latest is null ? (null, null) : (latest.CitationCount, latest.SourceType);
    }

    public static string? PrimarySource(Publication publication)
    {
        var source = publication.Sources.OrderByDescending(x => x.LastImportedAt).FirstOrDefault(x => x.SourceType != ScienceCodes.Manual)
                     ?? publication.Sources.OrderByDescending(x => x.LastImportedAt).FirstOrDefault();
        return source is null ? null : ScienceCodes.SourceLabel(source.SourceType);
    }

    public static string? ReadIncomingTitle(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString();
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private static AuthorDto ToAuthor(PublicationAuthor link) => new()
    {
        Id = link.AuthorId,
        LastName = link.Author.LastName,
        FirstName = link.Author.FirstName,
        MiddleName = link.Author.MiddleName,
        FullName = link.Author.FullName,
        ShortName = link.Author.ShortName,
        AlternativeName = link.Author.AlternativeName,
        Orcid = link.Author.Orcid,
        ElibraryAuthorId = link.Author.ElibraryAuthorId,
        SpinCode = link.Author.SpinCode,
        Affiliation = link.Author.Affiliation,
        AuthorOrder = link.AuthorOrder,
        IsCorrespondingAuthor = link.IsCorrespondingAuthor
    };

    private static SourceDto ToSource(PublicationSource source) => new()
    {
        Id = source.Id,
        SourceType = source.SourceType,
        SourceLabel = ScienceCodes.SourceLabel(source.SourceType),
        ExternalId = source.ExternalId,
        ExternalUrl = source.ExternalUrl,
        FirstImportedAt = source.FirstImportedAt,
        LastImportedAt = source.LastImportedAt
    };

    private static CitationDto ToCitation(CitationHistory citation) => new()
    {
        Id = citation.Id,
        SourceType = citation.SourceType,
        SourceLabel = ScienceCodes.SourceLabel(citation.SourceType),
        CitationCount = citation.CitationCount,
        MeasuredAt = citation.MeasuredAt
    };

    private static IndexingDto ToIndexing(PublicationIndexing indexing) => new()
    {
        Id = indexing.Id,
        IndexType = indexing.IndexType,
        IndexLabel = ScienceCodes.IndexLabel(indexing.IndexType),
        Status = indexing.Status,
        StatusLabel = ScienceCodes.StatusLabel(indexing.Status),
        Source = indexing.Source,
        VerifiedAt = indexing.VerifiedAt,
        Comment = indexing.Comment
    };

    private static ChangeHistoryDto ToHistory(PublicationChangeHistory history) => new()
    {
        Id = history.Id,
        ChangedBy = history.ChangedBy,
        ChangeSource = history.ChangeSource,
        PreviousValues = history.PreviousValues,
        NewValues = history.NewValues,
        ChangedAt = history.ChangedAt
    };
}
