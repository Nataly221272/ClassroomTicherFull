using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Contracts.Auth;
using SmartUniversity.Contracts.Settings;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Identity.Services;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Modules.Identity.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IdentityApiService _identity;
    private readonly ILessonReminders _reminders;

    [ObservableProperty] private string selectedTheme = "System";
    [ObservableProperty] private bool notificationsEnabled = true;
    [ObservableProperty] private ReminderOption? selectedReminder;
    [ObservableProperty] private string currentPassword = string.Empty;
    [ObservableProperty] private string newPassword = string.Empty;
    [ObservableProperty] private string confirmNewPassword = string.Empty;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string? statusMessage;
    [ObservableProperty] private string? errorMessage;

    public IReadOnlyList<string> Themes { get; } = ["Light", "Dark", "System"];

    public IReadOnlyList<ReminderOption> ReminderOptions { get; } =
    [
        new() { Minutes = 5, Title = "За 5 минут" },
        new() { Minutes = 10, Title = "За 10 минут" },
        new() { Minutes = 15, Title = "За 15 минут" },
        new() { Minutes = 30, Title = "За 30 минут" },
        new() { Minutes = 60, Title = "За 60 минут" }
    ];

    public SettingsViewModel(IdentityApiService identity, ILessonReminders reminders)
    {
        _identity = identity;
        _reminders = reminders;
        SelectedReminder = ReminderOptions.First(option => option.Minutes == 15);
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var settings = await _identity.GetSettingsAsync();
            if (settings is null)
            {
                return;
            }

            SelectedTheme = settings.Theme;
            NotificationsEnabled = settings.NotificationsEnabled;
            SelectedReminder = ReminderOptions.FirstOrDefault(option => option.Minutes == settings.ReminderMinutesBeforeClass)
                               ?? ReminderOptions.First(option => option.Minutes == 15);
            ApplyTheme(SelectedTheme);
            await _reminders.ApplyPreferenceAsync(SelectedReminder.Minutes, NotificationsEnabled);
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = null;
            var minutes = SelectedReminder?.Minutes ?? 15;
            if (minutes is not (5 or 10 or 15 or 30 or 60))
            {
                minutes = 15;
            }

            await _identity.SaveSettingsAsync(new UserSettingsDto
            {
                UserId = string.Empty,
                Language = "ru",
                Theme = SelectedTheme,
                NotificationsEnabled = NotificationsEnabled,
                ReminderMinutesBeforeClass = minutes
            });
            await _reminders.ApplyPreferenceAsync(minutes, NotificationsEnabled);
            ApplyTheme(SelectedTheme);
            StatusMessage = "Настройки сохранены.";
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ChangePasswordAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = null;
            await _identity.ChangePasswordAsync(new ChangePasswordRequest
            {
                CurrentPassword = CurrentPassword,
                NewPassword = NewPassword,
                ConfirmNewPassword = ConfirmNewPassword
            });
            CurrentPassword = NewPassword = ConfirmNewPassword = string.Empty;
            StatusMessage = "Пароль изменён.";
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        await _identity.LogoutAsync();
        await Shell.Current.GoToAsync("//welcome");
    }

    private static void ApplyTheme(string theme)
    {
        Application.Current!.UserAppTheme = theme switch
        {
            "Light" => AppTheme.Light,
            "Dark" => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }
}
