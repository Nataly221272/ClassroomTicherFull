using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Modules.Schedule.ViewModels;

public partial class LessonFormViewModel : ObservableObject
{
    private readonly ScheduleApiService _api;
    private readonly ILessonReminders _reminders;
    private readonly ScheduleFeed _feed;
    private Guid? _lessonId;
    private bool _loading;

    [ObservableProperty] private bool isEdit;
    [ObservableProperty] private DateTime lessonDate = DateTime.Today;
    [ObservableProperty] private TimeSpan startTime = TimeSpan.FromHours(8);
    [ObservableProperty] private TimeSpan endTime = TimeSpan.FromHours(9.5);
    [ObservableProperty] private string subject = string.Empty;
    [ObservableProperty] private string room = string.Empty;
    [ObservableProperty] private string building = string.Empty;
    [ObservableProperty] private string groups = string.Empty;
    [ObservableProperty] private string topic = string.Empty;
    [ObservableProperty] private string notes = string.Empty;
    [ObservableProperty] private LessonTypeModel? selectedType;
    [ObservableProperty] private BellChoice? selectedBell;
    [ObservableProperty] private bool hasSeries;
    [ObservableProperty] private bool applyToSeries;
    [ObservableProperty] private bool showSeriesHint;
    [ObservableProperty] private bool showConflictConfirm;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;

    public string LessonIdText { get; set; } = string.Empty;
    public string DateText { get; set; } = string.Empty;
    public ObservableCollection<LessonTypeModel> LessonTypes { get; } = [];
    public ObservableCollection<BellChoice> Bells { get; } = [];

    public LessonFormViewModel(ScheduleApiService api, ILessonReminders reminders, ScheduleFeed feed)
    {
        _api = api;
        _reminders = reminders;
        _feed = feed;
    }

    partial void OnApplyToSeriesChanged(bool value) => ShowSeriesHint = value && HasSeries;

    partial void OnSelectedBellChanged(BellChoice? value)
    {
        if (_loading || value?.Start is null || value.End is null)
        {
            return;
        }

        StartTime = value.Start.Value.ToTimeSpan();
        EndTime = value.End.Value.ToTimeSpan();
    }

    [RelayCommand]
    private async Task AppearingAsync()
    {
        if (IsBusy || LessonTypes.Count > 0)
        {
            return;
        }

        await LoadAsync();
    }

    [RelayCommand]
    private Task SaveAsync() => SaveCoreAsync(confirmConflicts: false);

    [RelayCommand]
    private Task SaveDespiteConflictAsync() => SaveCoreAsync(confirmConflicts: true);

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (_lessonId is not Guid id)
        {
            return;
        }

        if (!await Shell.Current.DisplayAlertAsync("Удаление занятия", "Удалить это занятие?", "Удалить", "Отмена"))
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            await _api.DeleteAsync(id);
            try
            {
                await _reminders.RemoveAsync(id);
            }
            catch (Exception)
            {
                // The lesson is already deleted. Logout and the next load drop a leftover reminder.
            }

            await Shell.Current.GoToAsync("..");
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось удалить занятие.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            _loading = true;
            IsBusy = true;
            ErrorMessage = null;
            var types = await _api.GetLessonTypesAsync();
            var bells = await _api.GetBellsAsync();
            LessonTypes.Clear();
            foreach (var type in types.Where(x => x.IsActive).OrderBy(x => x.SortOrder))
            {
                LessonTypes.Add(type);
            }

            Bells.Clear();
            Bells.Add(new BellChoice { Title = "Без пары" });
            foreach (var bell in bells.Where(x => x.IsActive).OrderBy(x => x.PairNumber))
            {
                var name = string.IsNullOrWhiteSpace(bell.Name) ? string.Empty : $" · {bell.Name}";
                Bells.Add(new BellChoice
                {
                    Title = $"Пара {bell.PairNumber}{name} · {bell.StartsAt:HH:mm}–{bell.EndsAt:HH:mm}",
                    PairNumber = bell.PairNumber,
                    Start = bell.StartsAt,
                    End = bell.EndsAt
                });
            }

            if (Guid.TryParse(LessonIdText, out var id))
            {
                IsEdit = true;
                _lessonId = id;
                var lesson = await _api.GetLessonAsync(id);
                if (lesson is null)
                {
                    ErrorMessage = "Занятие не найдено.";
                    return;
                }

                Fill(lesson);
            }
            else
            {
                IsEdit = false;
                LessonDate = DateOnly.TryParse(DateText, out var date)
                    ? date.ToDateTime(TimeOnly.MinValue)
                    : DateTime.Today;
                SelectedBell = Bells[0];
                SelectedType = LessonTypes.FirstOrDefault();
            }
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось открыть форму.";
        }
        finally
        {
            _loading = false;
            IsBusy = false;
        }
    }

    private void Fill(LessonModel lesson)
    {
        LessonDate = lesson.LessonDate.ToDateTime(TimeOnly.MinValue);
        StartTime = lesson.StartsAt?.TimeOfDay ?? TimeSpan.FromHours(8);
        EndTime = lesson.EndsAt?.TimeOfDay ?? TimeSpan.FromHours(9.5);
        Subject = lesson.SubjectName ?? string.Empty;
        Room = lesson.Room ?? string.Empty;
        Building = lesson.Building ?? string.Empty;
        Groups = string.Join(", ", lesson.Groups.Select(x => x.GroupName).Where(x => !string.IsNullOrWhiteSpace(x)));
        Topic = lesson.Topic ?? string.Empty;
        Notes = lesson.Notes ?? string.Empty;
        SelectedType = LessonTypes.FirstOrDefault(x => x.Code == lesson.LessonTypeCode) ?? LessonTypes.FirstOrDefault();
        if (lesson.PairNumber is short pair && Bells.All(x => x.PairNumber != pair))
        {
            Bells.Add(new BellChoice { Title = $"Пара {pair}", PairNumber = pair });
        }

        SelectedBell = Bells.FirstOrDefault(x => x.PairNumber == lesson.PairNumber) ?? Bells[0];
        HasSeries = lesson.SeriesId is not null;
        ApplyToSeries = false;
        ShowSeriesHint = false;
    }

    private async Task SaveCoreAsync(bool confirmConflicts)
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = null;
        if (string.IsNullOrWhiteSpace(Subject))
        {
            ErrorMessage = "Укажите дисциплину.";
            return;
        }

        if (SelectedType is null)
        {
            ErrorMessage = "Выберите вид занятия.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Room))
        {
            ErrorMessage = "Укажите аудиторию.";
            return;
        }

        if (EndTime <= StartTime)
        {
            ErrorMessage = "Конец занятия должен быть позже начала.";
            return;
        }

        var date = DateOnly.FromDateTime(LessonDate);
        var start = ScheduleText.At(date, StartTime);
        var end = ScheduleText.At(date, EndTime);
        var names = Groups.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var buildingName = string.IsNullOrWhiteSpace(Building) ? null : Building.Trim();
        var topic = string.IsNullOrWhiteSpace(Topic) ? null : Topic.Trim();
        var note = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();

        try
        {
            IsBusy = true;
            ShowConflictConfirm = false;
            var applySeries = HasSeries && ApplyToSeries;
            LessonModel? saved;
            if (IsEdit && _lessonId is Guid id)
            {
                saved = await _api.UpdateAsync(id, new UpdateLessonBody
                {
                    SubjectName = Subject.Trim(),
                    LessonTypeCode = SelectedType.Code,
                    Room = Room.Trim(),
                    Building = buildingName,
                    GroupNames = names,
                    PairNumber = SelectedBell?.PairNumber,
                    LessonDate = date,
                    StartsAt = start,
                    EndsAt = end,
                    UtcOffsetMinutes = (int)start.Offset.TotalMinutes,
                    Topic = topic,
                    Notes = note,
                    ClearTopic = topic is null,
                    ClearNotes = note is null,
                    ApplyToSeries = applySeries,
                    ConfirmConflicts = confirmConflicts
                });
            }
            else
            {
                saved = await _api.CreateAsync(new CreateLessonBody
                {
                    SubjectName = Subject.Trim(),
                    LessonTypeCode = SelectedType.Code,
                    Room = Room.Trim(),
                    Building = buildingName,
                    GroupNames = names,
                    PairNumber = SelectedBell?.PairNumber,
                    LessonDate = date,
                    StartsAt = start,
                    EndsAt = end,
                    UtcOffsetMinutes = (int)start.Offset.TotalMinutes,
                    Topic = topic,
                    Notes = note,
                    ConfirmConflicts = confirmConflicts
                });
            }

            try
            {
                if (saved is not null)
                {
                    await _reminders.ApplyAsync(saved);
                }

                if (applySeries)
                {
                    await _feed.RefreshUpcomingAsync();
                }
            }
            catch (Exception)
            {
                // The lesson is already saved. The next online open refreshes reminders for the series.
            }

            await Shell.Current.GoToAsync("..");
        }
        catch (ApiException ex) when (ex.StatusCode == 409 && !confirmConflicts)
        {
            ErrorMessage = ex.Message;
            ShowConflictConfirm = true;
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось сохранить занятие.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
