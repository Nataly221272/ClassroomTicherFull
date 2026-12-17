namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class ImportBatchModel
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string? SourceType { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int? ItemsTotal { get; set; }
    public int? ItemsImported { get; set; }
}
