namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class CreateLessonBody
{
    public string? SubjectName { get; set; }
    public string? LessonTypeCode { get; set; }
    public string? Room { get; set; }
    public string? Building { get; set; }
    public List<string>? GroupNames { get; set; }
    public short? PairNumber { get; set; }
    public DateOnly LessonDate { get; set; }
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public int UtcOffsetMinutes { get; set; }
    public string? Topic { get; set; }
    public string? Notes { get; set; }
    public bool ConfirmConflicts { get; set; }
}

public sealed class UpdateLessonBody
{
    public string? SubjectName { get; set; }
    public string? LessonTypeCode { get; set; }
    public string? Room { get; set; }
    public string? Building { get; set; }
    public List<string>? GroupNames { get; set; }
    public short? PairNumber { get; set; }
    public DateOnly? LessonDate { get; set; }
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public int? UtcOffsetMinutes { get; set; }
    public string? Topic { get; set; }
    public string? Notes { get; set; }
    public bool ClearTopic { get; set; }
    public bool ClearNotes { get; set; }
    public bool ApplyToSeries { get; set; }
    public bool ConfirmConflicts { get; set; }
}
