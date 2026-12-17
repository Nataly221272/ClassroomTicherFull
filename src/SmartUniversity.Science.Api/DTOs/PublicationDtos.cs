namespace SmartUniversity.Science.Api.DTOs;

public sealed class AuthorInput
{
    public Guid? Id { get; set; }
    public string? LastName { get; set; }
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string? FullName { get; set; }
    public string? ShortName { get; set; }
    public string? AlternativeName { get; set; }
    public string? Orcid { get; set; }
    public string? ElibraryAuthorId { get; set; }
    public string? SpinCode { get; set; }
    public string? Affiliation { get; set; }
    public int? AuthorOrder { get; set; }
    public bool IsCorrespondingAuthor { get; set; }
}

public sealed class PublicationWriteRequest
{
    public string? Title { get; set; }
    public string? AlternativeTitle { get; set; }
    public string? PublicationType { get; set; }
    public int? PublicationTypeId { get; set; }
    public int? Year { get; set; }
    public DateOnly? PublicationDate { get; set; }
    public string? Journal { get; set; }
    public string? JournalIssn { get; set; }
    public string? JournalEissn { get; set; }
    public string? Publisher { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? Volume { get; set; }
    public string? Issue { get; set; }
    public string? PagesFrom { get; set; }
    public string? PagesTo { get; set; }
    public int? PageCount { get; set; }
    public string? Doi { get; set; }
    public string? Edn { get; set; }
    public string? Isbn { get; set; }
    public string? Issn { get; set; }
    public string? Language { get; set; }
    public string? Abstract { get; set; }
    public string? Keywords { get; set; }
    public string? Url { get; set; }
    public List<AuthorInput>? Authors { get; set; }
    public Guid? LinkExistingId { get; set; }
    public bool ConfirmPossibleDuplicate { get; set; }
}

public sealed class PersonalUpdateRequest
{
    public string? PersonalComment { get; set; }
    public bool IsFavorite { get; set; }
    public bool IncludeInReports { get; set; } = true;
}

public sealed class PublicationQuery
{
    public string? Search { get; set; }
    public int? Year { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public string? Type { get; set; }
    public string? Language { get; set; }
    public string? Source { get; set; }
    public bool? HasDoi { get; set; }
    public bool? HasEdn { get; set; }
    public string? Index { get; set; }
    public bool? HasCitations { get; set; }
    public bool? IncludeInReports { get; set; }
    public bool IncludeArchived { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class PublicationTypeDto
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string FieldSet { get; set; } = "";
}

public sealed class CreateTypeRequest
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? FieldSet { get; set; }
}

public sealed class AuthorDto
{
    public Guid Id { get; set; }
    public string LastName { get; set; } = "";
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string FullName { get; set; } = "";
    public string ShortName { get; set; } = "";
    public string? AlternativeName { get; set; }
    public string? Orcid { get; set; }
    public string? ElibraryAuthorId { get; set; }
    public string? SpinCode { get; set; }
    public string? Affiliation { get; set; }
    public int AuthorOrder { get; set; }
    public bool IsCorrespondingAuthor { get; set; }
}

public sealed class PublicationListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public int? Year { get; set; }
    public string TypeCode { get; set; } = "";
    public string TypeName { get; set; } = "";
    public string Authors { get; set; } = "";
    public string? Journal { get; set; }
    public int? CitationCount { get; set; }
    public string? CitationSource { get; set; }
    public string? SourceLabel { get; set; }
    public string? Doi { get; set; }
    public string? Edn { get; set; }
    public bool IsFavorite { get; set; }
    public bool IncludeInReports { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class PublicationPageDto
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
    public List<PublicationListItemDto> Items { get; set; } = [];
}

public sealed class SourceDto
{
    public Guid Id { get; set; }
    public string SourceType { get; set; } = "";
    public string SourceLabel { get; set; } = "";
    public string? ExternalId { get; set; }
    public string? ExternalUrl { get; set; }
    public DateTime FirstImportedAt { get; set; }
    public DateTime LastImportedAt { get; set; }
}

public sealed class CitationDto
{
    public Guid Id { get; set; }
    public string SourceType { get; set; } = "";
    public string SourceLabel { get; set; } = "";
    public int CitationCount { get; set; }
    public DateTime MeasuredAt { get; set; }
}

public sealed class IndexingDto
{
    public Guid Id { get; set; }
    public string IndexType { get; set; } = "";
    public string IndexLabel { get; set; } = "";
    public string Status { get; set; } = "";
    public string StatusLabel { get; set; } = "";
    public string? Source { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? Comment { get; set; }
}

public sealed class ChangeHistoryDto
{
    public Guid Id { get; set; }
    public string ChangedBy { get; set; } = "";
    public string ChangeSource { get; set; } = "";
    public string? PreviousValues { get; set; }
    public string? NewValues { get; set; }
    public DateTime ChangedAt { get; set; }
}

public sealed class PublicationDetailsDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? AlternativeTitle { get; set; }
    public string TypeCode { get; set; } = "";
    public string TypeName { get; set; } = "";
    public string FieldSet { get; set; } = "";
    public int? Year { get; set; }
    public DateOnly? PublicationDate { get; set; }
    public string? Journal { get; set; }
    public string? Publisher { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? Volume { get; set; }
    public string? Issue { get; set; }
    public string? PagesFrom { get; set; }
    public string? PagesTo { get; set; }
    public int? PageCount { get; set; }
    public string? Doi { get; set; }
    public string? Edn { get; set; }
    public string? Isbn { get; set; }
    public string? Issn { get; set; }
    public string? Language { get; set; }
    public string? Abstract { get; set; }
    public string? Keywords { get; set; }
    public string? Url { get; set; }
    public bool IsDeleted { get; set; }
    public bool IsFavorite { get; set; }
    public bool IncludeInReports { get; set; }
    public string? PersonalComment { get; set; }
    public bool CanEdit { get; set; }
    public string Bibliography { get; set; } = "";
    public int? CitationCount { get; set; }
    public string? CitationSource { get; set; }
    public string? SourceLabel { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<AuthorDto> Authors { get; set; } = [];
    public List<SourceDto> Sources { get; set; } = [];
    public List<CitationDto> Citations { get; set; } = [];
    public List<IndexingDto> Indexing { get; set; } = [];
    public List<ChangeHistoryDto> History { get; set; } = [];
}

public sealed class DuplicateCheckDto
{
    public string Outcome { get; set; } = "";
    public string Reason { get; set; } = "";
    public Guid? PublicationId { get; set; }
    public string? Title { get; set; }
    public List<Guid> RelatedIds { get; set; } = [];
}

public sealed class DuplicateCandidateDto
{
    public Guid Id { get; set; }
    public Guid? LeftPublicationId { get; set; }
    public string? LeftTitle { get; set; }
    public Guid? RightPublicationId { get; set; }
    public string? RightTitle { get; set; }
    public string? IncomingTitle { get; set; }
    public string MatchKind { get; set; } = "";
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed class ResolveDuplicateRequest
{
    public Guid CandidateId { get; set; }
    public string? Action { get; set; }
}
