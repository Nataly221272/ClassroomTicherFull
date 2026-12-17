namespace SmartUniversity.Schedule.Api.DTOs;

public sealed class ImportBatchDto
{
    public Guid Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string Source { get; set; } = string.Empty;
    public string? SourceType { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int? ItemsTotal { get; set; }
    public int? ItemsImported { get; set; }
}
