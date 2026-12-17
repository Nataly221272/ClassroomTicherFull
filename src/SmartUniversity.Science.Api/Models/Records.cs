namespace SmartUniversity.Science.Api.Models;

public sealed class PublicationType
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string FieldSet { get; set; } = "Generic";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Publication> Publications { get; set; } = new List<Publication>();
}

public sealed class Journal
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? AlternativeName { get; set; }
    public string? Issn { get; set; }
    public string? IssnNormalized { get; set; }
    public string? Eissn { get; set; }
    public string? EissnNormalized { get; set; }
    public string? Publisher { get; set; }
    public string? Country { get; set; }
    public string? Website { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<Publication> Publications { get; set; } = new List<Publication>();
}

public sealed class Author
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
    public ICollection<PublicationAuthor> Publications { get; set; } = new List<PublicationAuthor>();
}

public sealed class Publication
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? AlternativeTitle { get; set; }
    public int PublicationTypeId { get; set; }
    public PublicationType PublicationType { get; set; } = null!;
    public int? PublicationYear { get; set; }
    public DateOnly? PublicationDate { get; set; }
    public Guid? JournalId { get; set; }
    public Journal? Journal { get; set; }
    public string? Publisher { get; set; }
    public string? PublicationCity { get; set; }
    public string? Country { get; set; }
    public string? Volume { get; set; }
    public string? Issue { get; set; }
    public string? PagesFrom { get; set; }
    public string? PagesTo { get; set; }
    public int? PageCount { get; set; }
    public string? Doi { get; set; }
    public string? DoiNormalized { get; set; }
    public string? Edn { get; set; }
    public string? EdnNormalized { get; set; }
    public string? Isbn { get; set; }
    public string? Issn { get; set; }
    public string? Language { get; set; }
    public string? Abstract { get; set; }
    public string? Keywords { get; set; }
    public string? Url { get; set; }
    public bool IsDeleted { get; set; }
    public string? CreatedByTeacherId { get; set; }
    public string ProtectedFields { get; set; } = "[]";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ICollection<PublicationAuthor> Authors { get; set; } = new List<PublicationAuthor>();
    public ICollection<TeacherPublication> Teachers { get; set; } = new List<TeacherPublication>();
    public ICollection<PublicationSource> Sources { get; set; } = new List<PublicationSource>();
    public ICollection<CitationHistory> Citations { get; set; } = new List<CitationHistory>();
    public ICollection<PublicationIndexing> Indexing { get; set; } = new List<PublicationIndexing>();
    public ICollection<PublicationChangeHistory> History { get; set; } = new List<PublicationChangeHistory>();
}

public sealed class PublicationAuthor
{
    public Guid Id { get; set; }
    public Guid PublicationId { get; set; }
    public Publication Publication { get; set; } = null!;
    public Guid AuthorId { get; set; }
    public Author Author { get; set; } = null!;
    public int AuthorOrder { get; set; }
    public bool IsCorrespondingAuthor { get; set; }
}

public sealed class TeacherPublication
{
    public Guid Id { get; set; }
    public string TeacherId { get; set; } = "";
    public Guid PublicationId { get; set; }
    public Publication Publication { get; set; } = null!;
    public string? PersonalComment { get; set; }
    public bool IsFavorite { get; set; }
    public bool IncludeInReports { get; set; } = true;
    public DateTime AddedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class PublicationSource
{
    public Guid Id { get; set; }
    public Guid PublicationId { get; set; }
    public Publication Publication { get; set; } = null!;
    public string SourceType { get; set; } = "";
    public string? ExternalId { get; set; }
    public string? ExternalUrl { get; set; }
    public DateTime FirstImportedAt { get; set; }
    public DateTime LastImportedAt { get; set; }
    public string? SourceData { get; set; }
}

public sealed class CitationHistory
{
    public Guid Id { get; set; }
    public Guid PublicationId { get; set; }
    public Publication Publication { get; set; } = null!;
    public string SourceType { get; set; } = "";
    public int CitationCount { get; set; }
    public DateTime MeasuredAt { get; set; }
}

public sealed class PublicationIndexing
{
    public Guid Id { get; set; }
    public Guid PublicationId { get; set; }
    public Publication Publication { get; set; } = null!;
    public string IndexType { get; set; } = "";
    public string Status { get; set; } = "";
    public string? Source { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? Comment { get; set; }
}

public sealed class ImportBatch
{
    public Guid Id { get; set; }
    public string TeacherId { get; set; } = "";
    public string ExternalBatchId { get; set; } = "";
    public string SourceType { get; set; } = "";
    public DateTime ImportedAt { get; set; }
    public int ReceivedCount { get; set; }
    public int CreatedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int LinkedCount { get; set; }
    public int SkippedCount { get; set; }
    public int RequiresReviewCount { get; set; }
    public int ErrorCount { get; set; }
    public string Status { get; set; } = "";
    public string? ResultJson { get; set; }
}

public sealed class PublicationChangeHistory
{
    public Guid Id { get; set; }
    public Guid PublicationId { get; set; }
    public Publication Publication { get; set; } = null!;
    public string ChangedBy { get; set; } = "";
    public string ChangeSource { get; set; } = "";
    public string? PreviousValues { get; set; }
    public string? NewValues { get; set; }
    public DateTime ChangedAt { get; set; }
}

public sealed class ScientificMetric
{
    public Guid Id { get; set; }
    public string TeacherId { get; set; } = "";
    public string SourceType { get; set; } = "";
    public string Origin { get; set; } = MetricOrigin.External;
    public int? PublicationCount { get; set; }
    public int? CitationCount { get; set; }
    public int? HIndex { get; set; }
    public DateTime MeasuredAt { get; set; }
}

public static class MetricOrigin
{
    public const string External = "External";
    public const string Calculated = "Calculated";
}

public sealed class DuplicateCandidate
{
    public Guid Id { get; set; }
    public string TeacherId { get; set; } = "";
    public Guid? LeftPublicationId { get; set; }
    public Publication? LeftPublication { get; set; }
    public Guid? RightPublicationId { get; set; }
    public Publication? RightPublication { get; set; }
    public string? ExternalId { get; set; }
    public string? IncomingJson { get; set; }
    public string MatchKind { get; set; } = "";
    public string Reason { get; set; } = "";
    public string Status { get; set; } = DuplicateStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedBy { get; set; }
}

public static class DuplicateStatus
{
    public const string Pending = "Pending";
    public const string Merged = "Merged";
    public const string Dismissed = "Dismissed";
    public const string Linked = "Linked";
}

public static class ImportStatuses
{
    public const string Processing = "Processing";
    public const string Completed = "Completed";
    public const string CompletedWithErrors = "CompletedWithErrors";
    public const string Failed = "Failed";
}

public static class ChangeSources
{
    public const string Manual = "Manual";
    public const string Import = "Import";
    public const string Merge = "Merge";
}
