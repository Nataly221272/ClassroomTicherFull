namespace SmartUniversity.Science.Api.DTOs;

public sealed class ImportAuthorDto
{
    public string? FullName { get; set; }
    public string? LastName { get; set; }
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public int? AuthorOrder { get; set; }
    public string? Orcid { get; set; }
    public string? ElibraryAuthorId { get; set; }
    public string? SpinCode { get; set; }
    public string? Affiliation { get; set; }
    public bool IsCorrespondingAuthor { get; set; }
}

public sealed class ImportIndexingDto
{
    public string? Type { get; set; }
    public string? Status { get; set; }
    public string? Source { get; set; }
    public string? Comment { get; set; }
}

public sealed class ImportPublicationDto
{
    public string? ExternalId { get; set; }
    public string? Title { get; set; }
    public string? AlternativeTitle { get; set; }
    public int? Year { get; set; }
    public DateOnly? PublicationDate { get; set; }
    public string? PublicationType { get; set; }
    public string? Journal { get; set; }
    public string? JournalIssn { get; set; }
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
    public int? CitationCount { get; set; }
    public List<ImportAuthorDto>? Authors { get; set; }
    public List<ImportIndexingDto>? Indexing { get; set; }
    public string? Url { get; set; }
}

public sealed class ImportBatchRequest
{
    public string? SchemaVersion { get; set; }
    public string? ImportBatchId { get; set; }
    public string? Source { get; set; }
    public string? TeacherId { get; set; }
    public DateTime? ImportedAt { get; set; }
    public List<ImportPublicationDto>? Publications { get; set; }
}

public sealed class ImportIssueDto
{
    public string? ExternalId { get; set; }
    public string Message { get; set; } = "";
}

public sealed class ImportResultDto
{
    public string ImportBatchId { get; set; } = "";
    public Guid? BatchId { get; set; }
    public int Received { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Linked { get; set; }
    public int Skipped { get; set; }
    public int RequiresReview { get; set; }
    public int ErrorCount { get; set; }
    public string Status { get; set; } = "";
    public List<ImportIssueDto> Errors { get; set; } = [];
    public List<ImportIssueDto> Reviews { get; set; } = [];
}

public sealed class HirschDto
{
    public int? HIndex { get; set; }
    public bool IsReliable { get; set; }
    public bool IsPreliminary { get; set; }
    public int KnownCount { get; set; }
    public int TotalCount { get; set; }
    public string Message { get; set; } = "";
    public string Origin { get; set; } = "";
    public string? SourceType { get; set; }
    public string? SourceLabel { get; set; }
}

public sealed class YearPointDto
{
    public int Year { get; set; }
    public int Count { get; set; }
}

public sealed class TypePointDto
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int Count { get; set; }
}

public sealed class TrendPointDto
{
    public int Year { get; set; }
    public int? Value { get; set; }
    public int KnownCount { get; set; }
}

public sealed class StatisticsDto
{
    public int TotalPublications { get; set; }
    public int CurrentYearPublications { get; set; }
    public int PeriodPublications { get; set; }
    public int? PeriodFrom { get; set; }
    public int? PeriodTo { get; set; }
    public int ArticleCount { get; set; }
    public int MonographCount { get; set; }
    public int TextbookCount { get; set; }
    public int StudyGuideCount { get; set; }
    public int ConferenceCount { get; set; }
    public int WithDoi { get; set; }
    public int WithEdn { get; set; }
    public int PublicationsWithoutYear { get; set; }
    public int DistinctAuthorCount { get; set; }
    public int CoauthorCount { get; set; }
    public string CoauthorDefinition { get; set; } = "";
    public Dictionary<string, int> ByIndex { get; set; } = [];
    public int? CitationSum { get; set; }
    public string? CitationSource { get; set; }
    public string? CitationSourceLabel { get; set; }
    public HirschDto? Hirsch { get; set; }
    public HirschDto? OfficialHirsch { get; set; }
    public DateTime? DataUpdatedAt { get; set; }
    public List<YearPointDto> Years { get; set; } = [];
    public List<TypePointDto> Types { get; set; } = [];
    public List<TrendPointDto> CitationTrend { get; set; } = [];
    public List<TrendPointDto> HirschTrend { get; set; } = [];
}

public sealed class MetricDto
{
    public Guid Id { get; set; }
    public string SourceType { get; set; } = "";
    public string SourceLabel { get; set; } = "";
    public string Origin { get; set; } = "";
    public int? PublicationCount { get; set; }
    public int? CitationCount { get; set; }
    public int? HIndex { get; set; }
    public DateTime MeasuredAt { get; set; }
}

public sealed class MetricsDto
{
    public HirschDto? Local { get; set; }
    public List<MetricDto> Official { get; set; } = [];
}

public sealed class SaveMetricRequest
{
    public string? SourceType { get; set; }
    public int? PublicationCount { get; set; }
    public int? CitationCount { get; set; }
    public int? HIndex { get; set; }
    public DateTime? MeasuredAt { get; set; }
}

public sealed class ReportRequest
{
    public string? Kind { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public List<string>? PublicationTypeCodes { get; set; }
    public List<string>? IndexTypes { get; set; }
    public List<Guid>? PublicationIds { get; set; }
    public string? Sort { get; set; }
    public string? CitationSource { get; set; }
    public string? UniversityName { get; set; }
    public string? Faculty { get; set; }
    public string? Department { get; set; }
    public string? TeacherName { get; set; }
    public string? Position { get; set; }
    public string? Format { get; set; }
}
