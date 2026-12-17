using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Modules.Schedule.ViewModels;

public partial class WeekViewModel : ObservableObject
{
    private readonly ScheduleFeed _feed;
    private bool _watching;
    private bool _busy;
    private int _generation;

    [ObservableProperty] private string weekTitle = string.Empty;
    [ObservableProperty] private string syncText = "Расписание ещё не синхронизировано";
    [ObservableProperty] private string? offlineMessage;
    [ObservableProperty] private bool isOffline;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool showEmpty;

    public string DateText { get; set; } = string.Empty;
    public ObservableCollection<WeekDaySection> Days { get; } = [];
    public DateOnly Anchor { get; private set; }

    public WeekViewModel(ScheduleFeed feed) => _feed = feed;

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
        Anchor = DateOnly.TryParse(DateText, out var parsed) ? parsed : ScheduleText.Today();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task PreviousAsync()
    {
        Anchor = ScheduleText.StartOfWeek(Anchor).AddDays(-7);
        DateText = Anchor.ToString("yyyy-MM-dd");
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextAsync()
    {
        Anchor = ScheduleText.StartOfWeek(Anchor).AddDays(7);
        DateText = Anchor.ToString("yyyy-MM-dd");
        await LoadAsync();
    }

    [RelayCommand]
    private Task OpenSelectedDayAsync() => Shell.Current.GoToAsync(ScheduleRoutes.WithDate(ScheduleRoutes.Day, Anchor));

    [RelayCommand]
    private Task OpenDayAsync(string? dateKey)
    {
        var date = DateOnly.TryParse(dateKey, out var parsed) ? parsed : Anchor;
        return Shell.Current.GoToAsync(ScheduleRoutes.WithDate(ScheduleRoutes.Day, date));
    }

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
        }
    }

    private async Task LoadOnceAsync()
    {
        var generation = _generation;
        var anchor = Anchor;
        var start = ScheduleText.StartOfWeek(anchor);
        WeekTitle = ScheduleText.WeekRange(start);
        try
        {
            var snapshot = await _feed.LoadWeekAsync(anchor);
            if (generation != _generation)
            {
                return;
            }

            ErrorMessage = null;
            SyncText = snapshot.SyncText;
            OfflineMessage = snapshot.OfflineMessage;
            IsOffline = snapshot.Offline;
            Days.Clear();
            var any = false;
            var offlineEmpty = snapshot.Offline && snapshot.Lessons.Count == 0;
            for (var i = 0; i < 7; i++)
            {
                var date = start.AddDays(i);
                var cards = snapshot.Lessons
                    .Where(x => x.LessonDate == date)
                    .OrderBy(x => x.StartsAt)
                    .Select(x => LessonCardItem.From(x, OpenLessonCommand))
                    .ToList();
                any |= cards.Count > 0;
                Days.Add(new WeekDaySection
                {
                    Title = ScheduleText.DayTitle(date),
                    DateKey = date.ToString("yyyy-MM-dd"),
                    IsEmpty = !offlineEmpty && cards.Count == 0,
                    OpenDayCommand = OpenDayCommand,
                    Lessons = new ObservableCollection<LessonCardItem>(cards)
                });
            }

            ShowEmpty = !snapshot.Offline && !any;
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

            Fail("Не удалось загрузить неделю.");
        }
    }

    private void Fail(string message)
    {
        ErrorMessage = message;
        IsOffline = false;
        OfflineMessage = null;
        ShowEmpty = false;
        Days.Clear();
    }
}
