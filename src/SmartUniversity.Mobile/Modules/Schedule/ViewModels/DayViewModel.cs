using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Modules.Schedule.ViewModels;

public partial class DayViewModel : ObservableObject
{
    private readonly ScheduleFeed _feed;
    private bool _watching;
    private bool _busy;
    private int _generation;

    [ObservableProperty] private string dayTitle = string.Empty;
    [ObservableProperty] private string syncText = "Расписание ещё не синхронизировано";
    [ObservableProperty] private string? offlineMessage;
    [ObservableProperty] private bool isOffline;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool showEmpty;

    public string DateText { get; set; } = string.Empty;
    public ObservableCollection<LessonCardItem> Lessons { get; } = [];
    public DateOnly Date { get; private set; }

    public DayViewModel(ScheduleFeed feed) => _feed = feed;

    public void AttachConnection()
    {
        if (_watching)
        {
            return;
        }

        _watching = true;
        _feed.ConnectionRestored += OnConnectionRestored;
    }

    public void DetachConnection()
    {
        if (!_watching)
        {
            return;
        }

        _watching = false;
        _feed.ConnectionRestored -= OnConnectionRestored;
    }

    [RelayCommand]
    private async Task AppearingAsync()
    {
        Date = DateOnly.TryParse(DateText, out var parsed) ? parsed : ScheduleText.Today();
        DayTitle = ScheduleText.DayTitle(Date);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task PreviousAsync()
    {
        Date = Date.AddDays(-1);
        DateText = Date.ToString("yyyy-MM-dd");
        DayTitle = ScheduleText.DayTitle(Date);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextAsync()
    {
        Date = Date.AddDays(1);
        DateText = Date.ToString("yyyy-MM-dd");
        DayTitle = ScheduleText.DayTitle(Date);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task TodayAsync()
    {
        Date = ScheduleText.Today();
        DateText = Date.ToString("yyyy-MM-dd");
        DayTitle = ScheduleText.DayTitle(Date);
        await LoadAsync();
    }

    [RelayCommand]
    private Task OpenWeekAsync() => Shell.Current.GoToAsync(ScheduleRoutes.WithDate(ScheduleRoutes.Week, Date));

    [RelayCommand]
    private Task OpenCreateAsync() => Shell.Current.GoToAsync(ScheduleRoutes.WithDate(ScheduleRoutes.Create, Date));

    [RelayCommand]
    private Task OpenLessonAsync(string? id)
        => Guid.TryParse(id, out var lessonId)
            ? Shell.Current.GoToAsync(ScheduleRoutes.WithId(ScheduleRoutes.Lesson, lessonId))
            : Task.CompletedTask;

    private void OnConnectionRestored(object? sender, EventArgs e)
        => MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());

    private async Task LoadAsync()
    {
        Interlocked.Increment(ref _generation);
        if (_busy)
        {
            return;
        }

        _busy = true;
        IsBusy = true;
        try
        {
            while (true)
            {
                var seen = _generation;
                await LoadOnceAsync();
                if (Volatile.Read(ref _generation) == seen)
                {
                    break;
                }
            }
        }
        finally
        {
            _busy = false;
            IsBusy = false;
            ShowEmpty = ErrorMessage is null && !IsOffline && Lessons.Count == 0;
        }
    }

    private async Task LoadOnceAsync()
    {
        var generation = _generation;
        var date = Date;
        try
        {
            var snapshot = await _feed.LoadDayAsync(date);
            if (generation != _generation)
            {
                return;
            }

            ErrorMessage = null;
            SyncText = snapshot.SyncText;
            OfflineMessage = snapshot.OfflineMessage;
            IsOffline = snapshot.Offline;
            Lessons.Clear();
            foreach (var lesson in snapshot.Lessons.OrderBy(x => x.StartsAt))
            {
                Lessons.Add(LessonCardItem.From(lesson, OpenLessonCommand));
            }
        }
        catch (ApiException ex)
        {
            if (generation != _generation)
            {
                return;
            }

            Fail(ex.Message);
        }
        catch (Exception)
        {
            if (generation != _generation)
            {
                return;
            }

            Fail("Не удалось загрузить день.");
        }
    }

    private void Fail(string message)
    {
        ErrorMessage = message;
        IsOffline = false;
        OfflineMessage = null;
        Lessons.Clear();
    }
}
