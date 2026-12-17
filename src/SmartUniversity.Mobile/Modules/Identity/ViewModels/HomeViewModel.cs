using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Mobile.Core.Configuration;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Identity.Services;

namespace SmartUniversity.Mobile.Modules.Identity.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly IdentityApiService _identity;
    private readonly IServiceEndpoints _endpoints;

    [ObservableProperty] private string displayName = "Преподаватель";
    [ObservableProperty] private string department = string.Empty;
    [ObservableProperty] private string position = string.Empty;
    [ObservableProperty] private string? photoUrl;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;

    public HomeViewModel(IdentityApiService identity, IServiceEndpoints endpoints)
    {
        _identity = identity;
        _endpoints = endpoints;
    }

    [RelayCommand]
    private async Task AppearingAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            var profile = await _identity.GetProfileAsync();
            if (profile is not null)
            {
                DisplayName = profile.ShortName;
                Department = profile.Department ?? "Кафедра не указана";
                Position = profile.Position ?? "Должность не указана";
                PhotoUrl = string.IsNullOrWhiteSpace(profile.PhotoUrl)
                    ? null
                    : new Uri(_endpoints.GetBaseAddress(ServiceNames.Identity), profile.PhotoUrl.TrimStart('/')).ToString();
            }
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

    [RelayCommand] private Task OpenScheduleAsync() => Shell.Current.GoToAsync("//main/schedule");
    [RelayCommand] private Task OpenImportAsync() => Shell.Current.GoToAsync("document-import");
    [RelayCommand] private Task OpenElibraryAsync() => Shell.Current.GoToAsync("placeholder?title=Интеграция с eLIBRARY");
    [RelayCommand] private Task OpenProfileAsync() => Shell.Current.GoToAsync("//main/profile");
    [RelayCommand] private Task OpenSettingsAsync() => Shell.Current.GoToAsync("settings");
}
