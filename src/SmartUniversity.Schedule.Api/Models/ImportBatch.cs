namespace SmartUniversity.Schedule.Api.Models;

public sealed class ImportBatch
{
    public Guid Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string Source { get; set; } = string.Empty;
    public string? SourceType { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? ResultJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int? ItemsTotal { get; set; }
    public int? ItemsImported { get; set; }

    public ICollection<LessonChangeHistory> ChangeHistory { get; set; } = new List<LessonChangeHistory>();
}
