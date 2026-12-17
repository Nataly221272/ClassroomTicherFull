using System.ComponentModel.DataAnnotations;

namespace SmartUniversity.DocumentImport.Api.DTOs;

public sealed class DocumentDto
{
    public Guid Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string FileFormat { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public DateTimeOffset UploadedAt { get; set; }
    public bool FileDeleted { get; set; }
    public Guid? LatestJobId { get; set; }
}

public sealed class StartImportRequest
{
    public Guid DocumentId { get; set; }
    [MaxLength(32)]
    public string? TemplateType { get; set; }
    public DateOnly? PeriodFrom { get; set; }
    public DateOnly? PeriodTo { get; set; }
    public List<string>? Aliases { get; set; }
    public List<NamesakeDto>? Namesakes { get; set; }
}

public sealed class NamesakeDto
{
    [MaxLength(150)]
    public string LastName { get; set; } = string.Empty;
    [MaxLength(150)]
    public string FirstName { get; set; } = string.Empty;
    [MaxLength(150)]
    public string? MiddleName { get; set; }
}

public sealed class SpellingsDto
{
    public List<string> Aliases { get; set; } = [];
    public List<NamesakeDto> Namesakes { get; set; } = [];
}

public sealed class ImportStatusDto
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public string? DocumentName { get; set; }
    public string? FileFormat { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Stage { get; set; }
    public string? TemplateType { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int Revision { get; set; }
    public Guid? PreviousJobId { get; set; }
    public int LessonCount { get; set; }
    public int RecognizedCount { get; set; }
    public int ReviewCount { get; set; }
    public int ErrorCount { get; set; }
    public int ImportedCount { get; set; }
}

public sealed class ImportResultViewDto
{
    public ImportStatusDto Job { get; set; } = new();
    public List<LessonViewDto> Lessons { get; set; } = [];
    public List<WarningDto> Warnings { get; set; } = [];
}

public sealed class LessonViewDto
{
    public Guid Id { get; set; }
    public string? TeacherName { get; set; }
    public string TeacherMatch { get; set; } = string.Empty;
    public DateOnly? LessonDate { get; set; }
    public int? DayOfWeek { get; set; }
    public short? PairNumber { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string? Subject { get; set; }
    public string? LessonType { get; set; }
    public List<string> Groups { get; set; } = [];
    public string? Classroom { get; set; }
    public string? Building { get; set; }
    public string? Comment { get; set; }
    public string? OriginalText { get; set; }
    public int? PageNumber { get; set; }
    public string? SourcePosition { get; set; }
    public string RecognitionStatus { get; set; } = string.Empty;
    public bool IsConfirmed { get; set; }
    public bool IsExcluded { get; set; }
    public string? ExternalId { get; set; }
    public double? OcrConfidence { get; set; }
    public List<WarningDto> Warnings { get; set; } = [];
}

public sealed class WarningDto
{
    public Guid? LessonId { get; set; }
    public string Severity { get; set; } = string.Empty;
    public string ErrorCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class UpdateLessonsRequest
{
    public List<LessonEditDto> Lessons { get; set; } = [];
}

public sealed class LessonEditDto
{
    public Guid Id { get; set; }
    public string? LessonDate { get; set; }
    public int? DayOfWeek { get; set; }
    public short? PairNumber { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public string? Subject { get; set; }
    public string? LessonType { get; set; }
    public List<string>? Groups { get; set; }
    public string? Classroom { get; set; }
    public string? Building { get; set; }
    public string? Comment { get; set; }
    public bool IsConfirmed { get; set; }
    public bool IsExcluded { get; set; }
}

public sealed class ConfirmRequest
{
    public List<Guid>? LessonIds { get; set; }
    public bool ConfirmRecognized { get; set; }
}

public sealed class SendResultDto
{
    public Guid ImportJobId { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid? ExternalBatchId { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int Ambiguous { get; set; }
    public int Errors { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class TemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ParserType { get; set; } = string.Empty;
}
