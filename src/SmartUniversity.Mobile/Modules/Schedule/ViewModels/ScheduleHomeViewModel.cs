using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Modules.Schedule.ViewModels;

public partial class ScheduleHomeViewModel : ObservableObject
{
    private readonly ScheduleFeed _feed;
    private bool _started;
    private bool _watching;
    private bool _busy;
    private int _generation;

    [ObservableProperty] private string todayText = string.Empty;
    [ObservableProperty] private string selectedDayText = string.Empty;
    [ObservableProperty] private string syncText = "Расписание ещё не синхронизировано";
    [ObservableProperty] private string? offlineMessage;
    [ObservableProperty] private bool isOffline;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool showEmpty;

    public ObservableCollection<CalendarDayItem> Days { get; } = [];
    public ObservableCollection<LessonCardItem> Lessons { get; } = [];
    public DateOnly SelectedDate { get; private set; }

    public ScheduleHomeViewModel(ScheduleFeed feed) => _feed = feed;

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
        if (!_started)
        {
            _started = true;
            SelectedDate = ScheduleText.Today();
            TodayText = ScheduleText.TodayLine(SelectedDate);
            BuildWeek(SelectedDate);
        }
        else
        {
            TodayText = ScheduleText.TodayLine(ScheduleText.Today());
        }

        await LoadDayAsync();
    }

    [RelayCommand]
    private async Task SelectDayAsync(string? dateKey)
    {
        if (!TryParse(dateKey, out var date))
        {
            return;
        }

        SelectedDate = date;
        MarkSelected();
        await LoadDayAsync();
    }

    [RelayCommand]
    private async Task TodayAsync()
    {
        SelectedDate = ScheduleText.Today();
        BuildWeek(SelectedDate);
        await LoadDayAsync();
    }

    [RelayCommand]
    private async Task PreviousWeekAsync() => await ShiftWeekAsync(-1);

    [RelayCommand]
    private async Task NextWeekAsync() => await ShiftWeekAsync(1);

    [RelayCommand]
    private Task OpenDayAsync() => Shell.Current.GoToAsync(ScheduleRoutes.WithDate(ScheduleRoutes.Day, SelectedDate));

    [RelayCommand]
    private Task OpenWeekAsync() => Shell.Current.GoToAsync(ScheduleRoutes.WithDate(ScheduleRoutes.Week, SelectedDate));

    [RelayCommand]
    private Task OpenCreateAsync() => Shell.Current.GoToAsync(ScheduleRoutes.WithDate(ScheduleRoutes.Create, SelectedDate));

    [RelayCommand]
    private Task OpenImportsAsync() => Shell.Current.GoToAsync(ScheduleRoutes.Imports);

    [RelayCommand]
    private Task OpenLessonAsync(string? id)
        => Guid.TryParse(id, out var lessonId)
            ? Shell.Current.GoToAsync(ScheduleRoutes.WithId(ScheduleRoutes.Lesson, lessonId))
            : Task.CompletedTask;

    private async Task ShiftWeekAsync(int direction)
    {
        var weekday = ((int)SelectedDate.DayOfWeek + 6) % 7;
        var monday = ScheduleText.StartOfWeek(SelectedDate).AddDays(7 * direction);
        SelectedDate = monday.AddDays(weekday);
        BuildWeek(SelectedDate);
        await LoadDayAsync();
    }

    private void BuildWeek(DateOnly selected)
    {
        var today = ScheduleText.Today();
        var start = ScheduleText.StartOfWeek(selected);
        Days.Clear();
        for (var i = 0; i < 7; i++)
        {
            var date = start.AddDays(i);
            var item = new CalendarDayItem
            {
                Date = date,
                Weekday = ScheduleText.ShortWeekday(date),
                Number = date.Day.ToString(),
                DateKey = date.ToString("yyyy-MM-dd"),
                IsToday = date == today,
                SelectCommand = SelectDayCommand
            };
            item.IsSelected = date == selected;
            item.ApplyColors();
            Days.Add(item);
        }

        SelectedDayText = ScheduleText.DayTitle(selected);
    }

    private void MarkSelected()
    {
        foreach (var day in Days)
        {
            day.IsSelected = day.Date == SelectedDate;
        }

        SelectedDayText = ScheduleText.DayTitle(SelectedDate);
    }

    private void OnConnectionRestored(object? sender, EventArgs e)
        => MainThread.BeginInvokeOnMainThread(async () => await LoadDayAsync());

    private async Task LoadDayAsync()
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
        var date = SelectedDate;
        try
        {
            var snapshot = await _feed.LoadDayAsync(date);
            if (generation != _generation)
            {
                return;
            }

            ErrorMessage = null;
            Apply(snapshot);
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

            Fail("Не удалось загрузить расписание.");
        }
    }

    private void Apply(ScheduleSnapshot snapshot)
    {
        SyncText = snapshot.SyncText;
        OfflineMessage = snapshot.OfflineMessage;
        IsOffline = snapshot.Offline;
        Lessons.Clear();
        foreach (var lesson in snapshot.Lessons.OrderBy(x => x.StartsAt))
        {
            Lessons.Add(LessonCardItem.From(lesson, OpenLessonCommand));
        }
    }

    private void Fail(string message)
    {
        ErrorMessage = message;
        IsOffline = false;
        OfflineMessage = null;
        Lessons.Clear();
    }

    private static bool TryParse(string? value, out DateOnly date)
        => DateOnly.TryParse(value, out date);
}
