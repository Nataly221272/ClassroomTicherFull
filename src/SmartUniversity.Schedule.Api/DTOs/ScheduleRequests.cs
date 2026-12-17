using System.ComponentModel.DataAnnotations;

namespace SmartUniversity.Schedule.Api.DTOs;

public sealed class CreateLessonRequest
{
    public Guid? SubjectId { get; set; }

    [MaxLength(200)]
    public string? SubjectName { get; set; }

    public int? LessonTypeId { get; set; }

    [MaxLength(32)]
    public string? LessonTypeCode { get; set; }

    public Guid? ClassroomId { get; set; }

    [MaxLength(80)]
    public string? Room { get; set; }

    [MaxLength(120)]
    public string? Building { get; set; }

    public List<Guid>? GroupIds { get; set; }

    public List<string>? GroupNames { get; set; }

    public int? BellScheduleId { get; set; }

    public short? PairNumber { get; set; }

    public DateOnly LessonDate { get; set; }

    public DateTimeOffset? StartsAt { get; set; }

    public DateTimeOffset? EndsAt { get; set; }

    [Range(-840, 840)]
    public int UtcOffsetMinutes { get; set; }

    [MaxLength(300)]
    public string? Topic { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    [MaxLength(128)]
    public string? ExternalId { get; set; }

    public bool ConfirmConflicts { get; set; }
}

public sealed class UpdateLessonRequest
{
    public Guid? SubjectId { get; set; }

    [MaxLength(200)]
    public string? SubjectName { get; set; }

    public int? LessonTypeId { get; set; }

    [MaxLength(32)]
    public string? LessonTypeCode { get; set; }

    public Guid? ClassroomId { get; set; }

    [MaxLength(80)]
    public string? Room { get; set; }

    [MaxLength(120)]
    public string? Building { get; set; }

    public List<Guid>? GroupIds { get; set; }

    public List<string>? GroupNames { get; set; }

    public int? BellScheduleId { get; set; }

    public short? PairNumber { get; set; }

    public DateOnly? LessonDate { get; set; }

    public DateTimeOffset? StartsAt { get; set; }

    public DateTimeOffset? EndsAt { get; set; }

    [Range(-840, 840)]
    public int? UtcOffsetMinutes { get; set; }

    [MaxLength(300)]
    public string? Topic { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public bool ClearTopic { get; set; }

    public bool ClearNotes { get; set; }

    public bool ApplyToSeries { get; set; }

    public bool ConfirmConflicts { get; set; }
}

public sealed class RecurringLessonRequest
{
    public Guid? SubjectId { get; set; }

    [MaxLength(200)]
    public string? SubjectName { get; set; }

    public int? LessonTypeId { get; set; }

    [MaxLength(32)]
    public string? LessonTypeCode { get; set; }

    public Guid? ClassroomId { get; set; }

    [MaxLength(80)]
    public string? Room { get; set; }

    [MaxLength(120)]
    public string? Building { get; set; }

    public List<Guid>? GroupIds { get; set; }

    public List<string>? GroupNames { get; set; }

    public int? BellScheduleId { get; set; }

    public short? PairNumber { get; set; }

    [MaxLength(32)]
    public string? Repeat { get; set; }

    public List<int>? DaysOfWeek { get; set; }

    [Range(0, 6)]
    public int DayOfWeek { get; set; }

    public DateOnly? AcademicWeekStart { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public DateOnly ValidFrom { get; set; }

    public DateOnly ValidTo { get; set; }

    [Range(-840, 840)]
    public int UtcOffsetMinutes { get; set; }

    [MaxLength(300)]
    public string? Topic { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public bool ConfirmConflicts { get; set; }
}

public sealed class UpdateScheduleSettingsRequest
{
    public DateOnly AcademicWeekStart { get; set; }
}

public sealed class ScheduleSettingsDto
{
    public DateOnly? AcademicWeekStart { get; set; }
}

public sealed class SaveBellScheduleRequest
{
    [Range(1, 20)]
    public short PairNumber { get; set; }

    public TimeOnly StartsAt { get; set; }

    public TimeOnly EndsAt { get; set; }

    [MaxLength(50)]
    public string? Name { get; set; }
}

public sealed class ConflictCheckRequest
{
    public DateTimeOffset StartsAt { get; set; }

    public DateTimeOffset EndsAt { get; set; }

    public Guid? ExcludeLessonId { get; set; }
}

public sealed class ImportScheduleRequest
{
    public Guid? BatchId { get; set; }

    [MaxLength(200)]
    public string? IdempotencyKey { get; set; }

    [Required]
    [MaxLength(500)]
    public string Source { get; set; } = string.Empty;

    [MaxLength(32)]
    public string? SourceType { get; set; }

    [Required]
    public List<CreateLessonRequest> Lessons { get; set; } = [];

    public bool ConfirmConflicts { get; set; }

    public bool OverwriteManualEdits { get; set; }
}

public sealed class LessonFilter
{
    public Guid? SubjectId { get; set; }

    public string? Subject { get; set; }

    public Guid? GroupId { get; set; }

    public string? Group { get; set; }

    public int? LessonTypeId { get; set; }

    public string? LessonType { get; set; }

    public Guid? ClassroomId { get; set; }

    public string? Classroom { get; set; }

    public string? Status { get; set; }

    public string? Search { get; set; }
}

public sealed class ConflictCheckDto
{
    public bool HasConflict { get; set; }

    public IReadOnlyList<LessonDto> Lessons { get; set; } = [];
}

public sealed class RecurringLessonsDto
{
    public Guid SeriesId { get; set; }

    public string Repeat { get; set; } = string.Empty;

    public int CreatedCount { get; set; }

    public IReadOnlyList<LessonDto> Lessons { get; set; } = [];
}

public sealed class ImportResultDto
{
    public Guid BatchId { get; set; }

    public string Status { get; set; } = string.Empty;

    public int ItemsTotal { get; set; }

    public int ItemsImported { get; set; }

    public int Created { get; set; }

    public int Updated { get; set; }

    public int Skipped { get; set; }

    public int Ambiguous { get; set; }

    public int Errors { get; set; }

    public IReadOnlyList<Guid> LessonIds { get; set; } = [];

    public IReadOnlyList<ImportItemResultDto> Items { get; set; } = [];
}

public sealed class ImportItemResultDto
{
    public int Index { get; set; }

    public string Outcome { get; set; } = string.Empty;

    public string? ExternalId { get; set; }

    public Guid? LessonId { get; set; }

    public string? Detail { get; set; }
}
