using SmartUniversity.Mobile.Modules.Schedule;

namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class ImportHistoryItem
{
    public string Source { get; init; } = string.Empty;
    public string StatusText { get; init; } = string.Empty;
    public string WhenText { get; init; } = string.Empty;
    public string CountsText { get; init; } = string.Empty;
    public string? ErrorText { get; init; }
    public bool HasError { get; init; }

    public static ImportHistoryItem From(ImportBatchModel batch)
    {
        var source = string.IsNullOrWhiteSpace(batch.SourceType)
            ? batch.Source
            : $"{batch.Source} · {batch.SourceType}";
        var total = batch.ItemsTotal ?? 0;
        var imported = batch.ItemsImported ?? 0;
        return new ImportHistoryItem
        {
            Source = string.IsNullOrWhiteSpace(source) ? "Источник не указан" : source,
            StatusText = ScheduleText.ImportStatus(batch.Status),
            WhenText = ScheduleText.Moment(batch.CreatedAt),
            CountsText = $"Строк: {total}, записано: {imported}",
            ErrorText = batch.ErrorMessage,
            HasError = !string.IsNullOrWhiteSpace(batch.ErrorMessage)
        };
    }
}
