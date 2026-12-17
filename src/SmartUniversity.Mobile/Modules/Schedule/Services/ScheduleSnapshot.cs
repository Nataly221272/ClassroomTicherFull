using SmartUniversity.Mobile.Modules.Schedule.Models;

namespace SmartUniversity.Mobile.Modules.Schedule.Services;

public sealed class ScheduleSnapshot
{
    public IReadOnlyList<LessonModel> Lessons { get; init; } = [];
    public bool Offline { get; init; }
    public string? OfflineMessage { get; init; }
    public DateTimeOffset? SyncedAt { get; init; }

    public string SyncText => SyncedAt is DateTimeOffset at
        ? $"Последняя синхронизация: {ScheduleText.Moment(at)}"
        : "Расписание ещё не синхронизировано";
}
