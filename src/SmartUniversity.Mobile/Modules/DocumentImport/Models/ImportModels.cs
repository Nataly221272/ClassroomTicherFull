namespace SmartUniversity.Mobile.Modules.DocumentImport.Models;

public sealed class DocumentItem
{
    public Guid Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string FileFormat { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public Guid? LatestJobId { get; set; }
}

public sealed class ImportJobItem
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
    public int LessonCount { get; set; }
    public int RecognizedCount { get; set; }
    public int ReviewCount { get; set; }
    public int ErrorCount { get; set; }
    public int ImportedCount { get; set; }

    public string Title => string.IsNullOrWhiteSpace(DocumentName) ? "Документ" : DocumentName;
    public string Summary => $"{CreatedAt.LocalDateTime:dd.MM.yyyy HH:mm} · {FileFormat} · {StatusTitle} · найдено {LessonCount}, импортировано {ImportedCount}";
    public string StatusTitle => Status switch
    {
        "Pending" => "В очереди",
        "Running" => "Обработка",
        "Ready" => "Готово к проверке",
        "Failed" => "Ошибка",
        "Sent" => "Отправлено",
        "SendFailed" => "Schedule недоступен",
        _ => Status
    };
}

public sealed class ImportResultItem
{
    public ImportJobItem Job { get; set; } = new();
    public List<ImportedLessonItem> Lessons { get; set; } = [];
    public List<ImportWarningItem> Warnings { get; set; } = [];
}

public sealed class ImportedLessonItem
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

    public string When => LessonDate is DateOnly date
        ? date.ToString("dd.MM.yyyy") + (StartTime is TimeOnly start ? " " + start.ToString("HH:mm") : "")
        : "Дата не определена";
    public string GroupsText => Groups.Count == 0 ? "Группа не указана" : string.Join(", ", Groups);
    public string Place => string.Join(", ", new[] { Building, Classroom }.Where(x => !string.IsNullOrWhiteSpace(x)));
    public string StatusTitle => RecognitionStatus switch
    {
        "Recognized" => "Распознано",
        "NeedsReview" => "Требуется проверка",
        "Error" => "Ошибка",
        _ => RecognitionStatus
    };
}

public sealed class ImportWarningItem
{
    public string Severity { get; set; } = string.Empty;
    public string ErrorCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class SendResultItem
{
    public Guid ImportJobId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int Ambiguous { get; set; }
    public int Errors { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class TemplateChoice
{
    public string Title { get; init; } = string.Empty;
    public string? ParserType { get; init; }
    public override string ToString() => Title;
}
