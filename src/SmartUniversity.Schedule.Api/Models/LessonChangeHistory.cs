namespace SmartUniversity.Schedule.Api.Models;

public sealed class LessonChangeHistory
{
    public Guid Id { get; set; }
    public Guid? LessonId { get; set; }
    public Lesson? Lesson { get; set; }
    public Guid RecordedLessonId { get; set; }
    public Guid? ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string ChangeType { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public string? Summary { get; set; }
    public string? PreviousValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? PayloadJson { get; set; }
}
