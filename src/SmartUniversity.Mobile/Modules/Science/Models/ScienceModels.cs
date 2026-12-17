namespace SmartUniversity.Mobile.Modules.Science.Models;

public sealed class ScienceType
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string FieldSet { get; set; } = "";
}

public sealed class ScienceAuthorInput
{
    public string? FullName { get; set; }
    public int AuthorOrder { get; set; }
}

public sealed class ScienceWrite
{
    public string? Title { get; set; }
    public string? PublicationType { get; set; }
    public int? Year { get; set; }
    public string? PublicationDate { get; set; }
    public string? Journal { get; set; }
    public string? Publisher { get; set; }
    public string? City { get; set; }
    public string? Volume { get; set; }
    public string? Issue { get; set; }
    public string? PagesFrom { get; set; }
    public string? PagesTo { get; set; }
    public int? PageCount { get; set; }
    public string? Doi { get; set; }
    public string? Edn { get; set; }
    public string? Language { get; set; }
    public string? Abstract { get; set; }
    public string? Keywords { get; set; }
    public string? Url { get; set; }
    public List<ScienceAuthorInput> Authors { get; set; } = [];
    public bool ConfirmPossibleDuplicate { get; set; }
}

public sealed class SciencePersonal
{
    public string? PersonalComment { get; set; }
    public bool IsFavorite { get; set; }
    public bool IncludeInReports { get; set; } = true;
}

public sealed class ScienceWork
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public int? Year { get; set; }
    public string TypeCode { get; set; } = "";
    public string TypeName { get; set; } = "";
    public string Authors { get; set; } = "";
    public string? Journal { get; set; }
    public int? CitationCount { get; set; }
    public string? SourceLabel { get; set; }
    public string? Doi { get; set; }
    public string? Edn { get; set; }
    public bool IsFavorite { get; set; }

    public string Meta
    {
        get
        {
            var year = Year?.ToString() ?? "год не указан";
            var citations = CitationCount is int count ? $"цитирования: {count}" : "цитирования неизвестны";
            return $"{TypeName} · {year} · {citations}";
        }
    }
}

public sealed class SciencePage
{
    public int Total { get; set; }
    public List<ScienceWork> Items { get; set; } = [];
}

public sealed class ScienceAuthor
{
    public string FullName { get; set; } = "";
    public string ShortName { get; set; } = "";
    public int AuthorOrder { get; set; }
    public string? Orcid { get; set; }
}

public sealed class ScienceSource
{
    public string SourceLabel { get; set; } = "";
    public string? ExternalId { get; set; }
}

public sealed class ScienceCitation
{
    public string SourceLabel { get; set; } = "";
    public int CitationCount { get; set; }
    public DateTime MeasuredAt { get; set; }
}

public sealed class ScienceIndex
{
    public string IndexLabel { get; set; } = "";
    public string StatusLabel { get; set; } = "";
}

public sealed class ScienceWorkDetails
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string TypeCode { get; set; } = "";
    public string TypeName { get; set; } = "";
    public int? Year { get; set; }
    public string? Journal { get; set; }
    public string? Publisher { get; set; }
    public string? City { get; set; }
    public string? Volume { get; set; }
    public string? Issue { get; set; }
    public string? PagesFrom { get; set; }
    public string? PagesTo { get; set; }
    public int? PageCount { get; set; }
    public string? Doi { get; set; }
    public string? Edn { get; set; }
    public string? Language { get; set; }
    public string? Abstract { get; set; }
    public string? Keywords { get; set; }
    public string? Url { get; set; }
    public bool IsFavorite { get; set; }
    public bool IncludeInReports { get; set; }
    public string? PersonalComment { get; set; }
    public bool CanEdit { get; set; }
    public string Bibliography { get; set; } = "";
    public int? CitationCount { get; set; }
    public string? SourceLabel { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ScienceAuthor> Authors { get; set; } = [];
}

public sealed class ScienceHirsch
{
    public int? HIndex { get; set; }
    public bool IsPreliminary { get; set; }
    public int KnownCount { get; set; }
    public int TotalCount { get; set; }
    public string Message { get; set; } = "";
    public string Origin { get; set; } = "";
    public string? SourceLabel { get; set; }
}

public sealed class SciencePoint
{
    public int Year { get; set; }
    public int Count { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int? Value { get; set; }
    public int KnownCount { get; set; }
}

public sealed class ScienceStatistics
{
    public int TotalPublications { get; set; }
    public int CurrentYearPublications { get; set; }
    public int ArticleCount { get; set; }
    public int MonographCount { get; set; }
    public int TextbookCount { get; set; }
    public int StudyGuideCount { get; set; }
    public int ConferenceCount { get; set; }
    public int WithDoi { get; set; }
    public int WithEdn { get; set; }
    public int DistinctAuthorCount { get; set; }
    public int CoauthorCount { get; set; }
    public string CoauthorDefinition { get; set; } = "";
    public int? CitationSum { get; set; }
    public string? CitationSourceLabel { get; set; }
    public ScienceHirsch? Hirsch { get; set; }
    public ScienceHirsch? OfficialHirsch { get; set; }
    public DateTime? DataUpdatedAt { get; set; }
    public List<SciencePoint> Years { get; set; } = [];
    public List<SciencePoint> Types { get; set; } = [];
    public List<SciencePoint> CitationTrend { get; set; } = [];
    public List<SciencePoint> HirschTrend { get; set; } = [];
}

public sealed class ScienceDuplicate
{
    public Guid Id { get; set; }
    public string? LeftTitle { get; set; }
    public string? IncomingTitle { get; set; }
    public string MatchKind { get; set; } = "";
    public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    public string TitleText => string.IsNullOrWhiteSpace(IncomingTitle) ? LeftTitle ?? "Без названия" : IncomingTitle!;

    public string KindText => MatchKind switch
    {
        "Possible" => "Возможное совпадение",
        "Conflict" => "Конфликт идентификаторов",
        "Existing" => "Уже есть в списке",
        _ => MatchKind
    };
}

public sealed class ScienceResolve
{
    public Guid CandidateId { get; set; }
    public string? Action { get; set; }
}

public sealed class ScienceImportIssue
{
    public string? ExternalId { get; set; }
    public string Message { get; set; } = "";
}

public sealed class ScienceImportResult
{
    public string ImportBatchId { get; set; } = "";
    public int Received { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Linked { get; set; }
    public int Skipped { get; set; }
    public int RequiresReview { get; set; }
    public int ErrorCount { get; set; }
    public string Status { get; set; } = "";
    public List<ScienceImportIssue> Errors { get; set; } = [];

    public string Summary =>
        $"{ImportBatchId}: получено {Received}, создано {Created}, обновлено {Updated}, связано {Linked}, пропущено {Skipped}, на проверке {RequiresReview}, ошибок {ErrorCount}";
}

public sealed class ScienceReportRequest
{
    public string? Kind { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public string? Sort { get; set; }
    public string? CitationSource { get; set; }
    public string? UniversityName { get; set; }
    public string? Department { get; set; }
    public string? TeacherName { get; set; }
    public string? Format { get; set; }
}

public sealed class ChartLine
{
    public string Label { get; init; } = "";
    public string ValueText { get; init; } = "";
    public double Width { get; init; }
}
