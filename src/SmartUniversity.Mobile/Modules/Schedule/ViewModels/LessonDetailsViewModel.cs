using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Modules.Schedule.ViewModels;

public partial class LessonDetailsViewModel : ObservableObject
{
    private readonly ScheduleApiService _api;
    private readonly ILessonReminders _reminders;
    private Guid _id;

    [ObservableProperty] private LessonCardItem? card;
    [ObservableProperty] private bool hasLesson;
    [ObservableProperty] private string topicText = "Тема не указана";
    [ObservableProperty] private string notesText = "Заметок нет";
    [ObservableProperty] private string externalText = string.Empty;
    [ObservableProperty] private bool hasExternalId;
    [ObservableProperty] private bool hasSeries;
    [ObservableProperty] private bool canCancel;
    [ObservableProperty] private bool canComplete;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;

    public string LessonIdText { get; set; } = string.Empty;

    public LessonDetailsViewModel(ScheduleApiService api, ILessonReminders reminders)
    {
        _api = api;
        _reminders = reminders;
    }

    [RelayCommand]
    private async Task AppearingAsync()
    {
        if (!Guid.TryParse(LessonIdText, out _id))
        {
            ErrorMessage = "Занятие не найдено.";
            return;
        }

        await LoadAsync();
    }

    [RelayCommand]
    private Task EditAsync() => Shell.Current.GoToAsync(ScheduleRoutes.WithId(ScheduleRoutes.Edit, _id));

    [RelayCommand]
    private async Task CancelAsync()
    {
        if (!await Shell.Current.DisplayAlertAsync("Отмена занятия", "Отменить это занятие?", "Отменить", "Назад"))
        {
            return;
        }

        await ChangeAsync(id => _api.CancelAsync(id));
    }

    [RelayCommand]
    private async Task CompleteAsync()
    {
        if (!await Shell.Current.DisplayAlertAsync("Проведение", "Отметить занятие как проведённое?", "Отметить", "Назад"))
        {
            return;
        }

        await ChangeAsync(id => _api.CompleteAsync(id));
    }

    private async Task ChangeAsync(Func<Guid, Task<LessonModel?>> action)
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            var updated = await action(_id);
            if (updated is null)
            {
                ErrorMessage = "Сервер не вернул занятие.";
                return;
            }

            Apply(updated);
            try
            {
                await _reminders.ApplyAsync(updated);
            }
            catch (Exception)
            {
                // The status is already saved. The next schedule load reschedules the reminder.
            }
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось изменить статус.";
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
            IsBusy = true;
            ErrorMessage = null;
            var lesson = await _api.GetLessonAsync(_id);
            if (lesson is null)
            {
                ErrorMessage = "Занятие не найдено.";
                HasLesson = false;
                return;
            }

            Apply(lesson);
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
            HasLesson = false;
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось открыть занятие.";
            HasLesson = false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Apply(LessonModel lesson)
    {
        Card = LessonCardItem.From(lesson, select: null);
        HasLesson = true;
        TopicText = string.IsNullOrWhiteSpace(lesson.Topic) ? "Тема не указана" : lesson.Topic;
        NotesText = string.IsNullOrWhiteSpace(lesson.Notes) ? "Заметок нет" : lesson.Notes;
        HasExternalId = !string.IsNullOrWhiteSpace(lesson.ExternalId);
        ExternalText = lesson.ExternalId ?? string.Empty;
        HasSeries = lesson.SeriesId is not null;
        CanCancel = lesson.Status == "Scheduled";
        CanComplete = lesson.Status == "Scheduled";
    }
}
