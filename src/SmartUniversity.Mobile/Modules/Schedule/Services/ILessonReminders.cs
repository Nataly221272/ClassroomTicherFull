using SmartUniversity.Mobile.Modules.Schedule.Models;

namespace SmartUniversity.Mobile.Modules.Schedule.Services;

public interface ILessonReminders
{
    Task ApplyAsync(LessonModel lesson, CancellationToken cancellationToken = default);

    Task RemoveAsync(Guid lessonId, CancellationToken cancellationToken = default);

    Task SyncAsync(IReadOnlyList<LessonModel> lessons, IReadOnlyList<Guid> removed, CancellationToken cancellationToken = default);

    Task ApplyPreferenceAsync(int minutes, bool enabled, CancellationToken cancellationToken = default);

    Task ClearCurrentUserAsync(CancellationToken cancellationToken = default);
}
