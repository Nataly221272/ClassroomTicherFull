using System.Text.Json;

namespace SmartUniversity.Schedule.Api.DTOs;

public sealed class LessonChangeHistoryDto
{
    public Guid Id { get; set; }
    public Guid LessonId { get; set; }
    public Guid? ImportBatchId { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string ChangeType { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public string? Summary { get; set; }
    public JsonElement? PreviousValues { get; set; }
    public JsonElement? NewValues { get; set; }
    public string? PayloadJson { get; set; }
}
