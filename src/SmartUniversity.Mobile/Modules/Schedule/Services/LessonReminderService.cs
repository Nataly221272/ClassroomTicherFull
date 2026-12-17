using System.Security.Cryptography;
using Plugin.LocalNotification;
using Plugin.LocalNotification.AndroidOption;
using SmartUniversity.Contracts.Settings;
using SmartUniversity.Mobile.Core.Authentication;
using SmartUniversity.Mobile.Core.Configuration;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;

namespace SmartUniversity.Mobile.Modules.Schedule.Services;

public sealed class LessonReminderService : ILessonReminders
{
    private readonly ScheduleCache _cache;
    private readonly AuthSession _session;
    private readonly IApiClient _api;
    private int _permissionRequested;
    private int _initialized;

    public LessonReminderService(ScheduleCache cache, AuthSession session, IApiClient api)
    {
        _cache = cache;
        _session = session;
        _api = api;
    }

    public async Task ApplyAsync(LessonModel lesson, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return;
        }

        await _cache.UpsertAsync(userId, lesson);
        var preference = await PreferenceAsync(userId, cancellationToken);
        await ScheduleOneAsync(lesson, preference);
    }

    public async Task RemoveAsync(Guid lessonId, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return;
        }

        await _cache.RemoveAsync(userId, lessonId);
        Cancel(lessonId);
    }

    public async Task SyncAsync(IReadOnlyList<LessonModel> lessons, IReadOnlyList<Guid> removed, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return;
        }

        var preference = await PreferenceAsync(userId, cancellationToken);
        foreach (var id in removed)
        {
            Cancel(id);
        }

        foreach (var lesson in lessons)
        {
            await ScheduleOneAsync(lesson, preference);
        }
    }

    public async Task ApplyPreferenceAsync(int minutes, bool enabled, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return;
        }

        var preference = new ReminderPreference(ScheduleCache.Normalize(minutes), enabled);
        await _cache.SavePreferenceAsync(userId, preference);
        var lessons = await _cache.ReadAllAsync(userId);
        foreach (var lesson in lessons)
        {
            await ScheduleOneAsync(lesson, preference);
        }
    }

    public async Task ClearCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return;
        }

        var lessons = await _cache.ReadAllAsync(userId);
        foreach (var lesson in lessons)
        {
            Cancel(lesson.Id);
        }
    }

    private async Task<ReminderPreference> PreferenceAsync(string userId, CancellationToken cancellationToken)
    {
        var stored = await _cache.GetPreferenceAsync(userId);
        if (stored is not null)
        {
            return stored.Value;
        }

        try
        {
            var settings = await _api.GetAsync<UserSettingsDto>(ServiceNames.Identity, "api/settings", cancellationToken);
            var preference = new ReminderPreference(
                ScheduleCache.Normalize(settings?.ReminderMinutesBeforeClass ?? 15),
                settings?.NotificationsEnabled ?? true);
            await _cache.SavePreferenceAsync(userId, preference);
            return preference;
        }
        catch (ApiException)
        {
            return new ReminderPreference(15, true);
        }
    }

    private async Task ScheduleOneAsync(LessonModel lesson, ReminderPreference preference)
    {
        if (!preference.Enabled || lesson.Status != "Scheduled" || lesson.StartsAt is null)
        {
            Cancel(lesson.Id);
            return;
        }

        var when = lesson.StartsAt.Value.LocalDateTime.AddMinutes(-preference.Minutes);
        if (when <= DateTime.Now)
        {
            Cancel(lesson.Id);
            return;
        }

        var service = await ServiceAsync();
        if (service is null)
        {
            return;
        }

        var room = string.IsNullOrWhiteSpace(lesson.Room) ? string.Empty : $", ауд. {lesson.Room.Trim()}";
        var request = new NotificationRequest
        {
            NotificationId = NotificationId(lesson.Id),
            Title = string.IsNullOrWhiteSpace(lesson.SubjectName) ? "Занятие" : lesson.SubjectName.Trim(),
            Description = $"Начало в {lesson.StartsAt.Value.LocalDateTime:HH:mm}{room}",
            Schedule = new NotificationRequestSchedule
            {
                NotifyTime = when
            },
            Android = new AndroidOptions
            {
                ChannelId = "smart-university-schedule"
            }
        };

        try
        {
            await service.Show(request);
        }
        catch (Exception)
        {
            // Windows and a missing Android service must not break the schedule screen.
        }
    }

    private void Cancel(Guid lessonId)
    {
        try
        {
            EnsureInitialized();
            var service = LocalNotificationCenter.Current;
            if (service.IsSupported)
            {
                service.Cancel([NotificationId(lessonId)]);
            }
        }
        catch (Exception)
        {
            // The plugin has no Windows implementation.
        }
    }

    private async Task<INotificationService?> ServiceAsync()
    {
        EnsureInitialized();
        INotificationService service;
        try
        {
            service = LocalNotificationCenter.Current;
            if (!service.IsSupported)
            {
                return null;
            }
        }
        catch (Exception)
        {
            return null;
        }

        if (Interlocked.Exchange(ref _permissionRequested, 1) == 0)
        {
            try
            {
#if ANDROID
                var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
                if (status != PermissionStatus.Granted)
                {
                    await Permissions.RequestAsync<Permissions.PostNotifications>();
                }
#endif
                await service.RequestNotificationPermission(new NotificationPermission
                {
                    AskPermission = true,
                    Android = new AndroidNotificationPermission
                    {
                        RequestPermissionToScheduleExactAlarm = true
                    }
                });
            }
            catch (Exception)
            {
                // Permission can be requested again on the next launch.
                Interlocked.Exchange(ref _permissionRequested, 0);
            }
        }

        return service;
    }

    private void EnsureInitialized()
    {
        if (Interlocked.Exchange(ref _initialized, 1) == 1)
        {
            return;
        }

        try
        {
            var services = IPlatformApplication.Current?.Services;
            if (services is not null)
            {
                new LocalNotificationInitializeService().Initialize(services);
            }
        }
        catch (Exception)
        {
            Interlocked.Exchange(ref _initialized, 0);
        }
    }

    private string? CurrentUserId() => AccessTokenUser.Read(_session.AccessToken);

    private static int NotificationId(Guid lessonId)
    {
        var hash = SHA256.HashData(lessonId.ToByteArray());
        var value = BitConverter.ToInt32(hash, 0) & 0x7FFFFFFF;
        return value == 0 ? 1 : value;
    }
}
