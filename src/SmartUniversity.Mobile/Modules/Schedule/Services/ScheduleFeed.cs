using SmartUniversity.Mobile.Core.Authentication;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;

namespace SmartUniversity.Mobile.Modules.Schedule.Services;

public sealed class ScheduleFeed
{
    private readonly ScheduleApiService _api;
    private readonly ScheduleCache _cache;
    private readonly ILessonReminders _reminders;
    private readonly AuthSession _session;
    private readonly object _gate = new();
    private DateTimeOffset _horizonAt = DateTimeOffset.MinValue;
    private bool _online;

    public ScheduleFeed(ScheduleApiService api, ScheduleCache cache, ILessonReminders reminders, AuthSession session)
    {
        _api = api;
        _cache = cache;
        _reminders = reminders;
        _session = session;
        _online = Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    public event EventHandler? ConnectionRestored;

    public Task<ScheduleSnapshot> LoadDayAsync(DateOnly date, CancellationToken cancellationToken = default)
        => LoadAsync(date, date, () => _api.GetDayAsync(date, cancellationToken), cancellationToken);

    public Task<ScheduleSnapshot> LoadWeekAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var start = ScheduleText.StartOfWeek(date);
        return LoadAsync(start, start.AddDays(6), () => _api.GetWeekAsync(date, cancellationToken), cancellationToken);
    }

    public Task RefreshUpcomingAsync(CancellationToken cancellationToken = default)
        => RefreshHorizonAsync(force: true, cancellationToken);

    private async Task<ScheduleSnapshot> LoadAsync(
        DateOnly from,
        DateOnly to,
        Func<Task<IReadOnlyList<LessonModel>>> fetch,
        CancellationToken cancellationToken)
    {
        var userId = AccessTokenUser.Read(_session.AccessToken);
        if (!IsOnline())
        {
            return await OfflineAsync(userId, from, to, networkDown: true);
        }

        try
        {
            var lessons = await fetch();
            var synced = await StoreAsync(userId, from, to, lessons, cancellationToken);
            await RefreshHorizonAsync(force: false, cancellationToken);
            return new ScheduleSnapshot
            {
                Lessons = lessons,
                SyncedAt = synced,
                Offline = false
            };
        }
        catch (ApiException ex) when (ex.StatusCode is null)
        {
            return await OfflineAsync(userId, from, to, networkDown: !IsOnline());
        }
        catch (HttpRequestException)
        {
            return await OfflineAsync(userId, from, to, networkDown: !IsOnline());
        }
    }

    private async Task RefreshHorizonAsync(bool force, CancellationToken cancellationToken)
    {
        var userId = AccessTokenUser.Read(_session.AccessToken);
        if (userId is null || !IsOnline())
        {
            return;
        }

        var now = DateTimeOffset.Now;
        lock (_gate)
        {
            if (!force && now - _horizonAt < TimeSpan.FromMinutes(2))
            {
                return;
            }

            _horizonAt = now;
        }

        try
        {
            var today = ScheduleText.Today();
            var until = today.AddDays(21);
            var lessons = await _api.GetPeriodAsync(today, until, cancellationToken);
            await StoreAsync(userId, today, until, lessons, cancellationToken);
        }
        catch (ApiException)
        {
            lock (_gate)
            {
                _horizonAt = DateTimeOffset.MinValue;
            }
        }
        catch (HttpRequestException)
        {
            lock (_gate)
            {
                _horizonAt = DateTimeOffset.MinValue;
            }
        }
    }

    private async Task<DateTimeOffset?> StoreAsync(
        string? userId,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<LessonModel> lessons,
        CancellationToken cancellationToken)
    {
        if (userId is null)
        {
            return DateTimeOffset.Now;
        }

        try
        {
            var removed = await _cache.ReplaceRangeAsync(userId, from, to, lessons);
            var synced = DateTimeOffset.Now;
            await _cache.SetSyncedAtAsync(userId, synced);
            await _reminders.SyncAsync(lessons, removed, cancellationToken);
            return synced;
        }
        catch (Exception)
        {
            return await SafeSyncedAtAsync(userId);
        }
    }

    private async Task<ScheduleSnapshot> OfflineAsync(string? userId, DateOnly from, DateOnly to, bool networkDown)
    {
        IReadOnlyList<LessonModel> lessons = [];
        DateTimeOffset? synced = null;
        if (userId is not null)
        {
            try
            {
                lessons = await _cache.ReadRangeAsync(userId, from, to);
                synced = await _cache.GetSyncedAtAsync(userId);
            }
            catch (Exception)
            {
                lessons = [];
                synced = null;
            }
        }

        var message = lessons.Count == 0
            ? networkDown
                ? "Нет сети. Сохранённого расписания нет."
                : "Сервер недоступен. Сохранённого расписания нет."
            : networkDown
                ? "Нет сети. Показано сохранённое расписание."
                : "Сервер недоступен. Показано сохранённое расписание.";

        return new ScheduleSnapshot
        {
            Lessons = lessons,
            SyncedAt = synced,
            Offline = true,
            OfflineMessage = message
        };
    }

    private async Task<DateTimeOffset?> SafeSyncedAtAsync(string userId)
    {
        try
        {
            return await _cache.GetSyncedAtAsync(userId);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs args)
    {
        var online = args.NetworkAccess == NetworkAccess.Internet;
        if (online && !_online)
        {
            _online = true;
            ConnectionRestored?.Invoke(this, EventArgs.Empty);
            return;
        }

        _online = online;
    }

    private static bool IsOnline() => Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
}
