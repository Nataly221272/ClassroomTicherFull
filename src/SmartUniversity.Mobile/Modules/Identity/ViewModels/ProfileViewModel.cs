using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Contracts.Profile;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Identity.Services;

namespace SmartUniversity.Mobile.Modules.Identity.ViewModels;

public partial class ProfileViewModel : ObservableObject
{
    private readonly IdentityApiService _identity;

    [ObservableProperty] private string lastName = string.Empty;
    [ObservableProperty] private string firstName = string.Empty;
    [ObservableProperty] private string middleName = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string phoneNumber = string.Empty;
    [ObservableProperty] private string university = string.Empty;
    [ObservableProperty] private string faculty = string.Empty;
    [ObservableProperty] private string department = string.Empty;
    [ObservableProperty] private string position = string.Empty;
    [ObservableProperty] private string academicDegree = string.Empty;
    [ObservableProperty] private string academicTitle = string.Empty;
    [ObservableProperty] private string shortName = string.Empty;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string? statusMessage;
    [ObservableProperty] private string? errorMessage;

    public ProfileViewModel(IdentityApiService identity)
    {
        _identity = identity;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            var profile = await _identity.GetProfileAsync();
            if (profile is null)
            {
                return;
            }

            LastName = profile.LastName;
            FirstName = profile.FirstName;
            MiddleName = profile.MiddleName ?? string.Empty;
            Email = profile.Email;
            PhoneNumber = profile.PhoneNumber ?? string.Empty;
            University = profile.University ?? string.Empty;
            Faculty = profile.Faculty ?? string.Empty;
            Department = profile.Department ?? string.Empty;
            Position = profile.Position ?? string.Empty;
            AcademicDegree = profile.AcademicDegree ?? string.Empty;
            AcademicTitle = profile.AcademicTitle ?? string.Empty;
            ShortName = profile.ShortName;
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
            var updated = await _identity.UpdateProfileAsync(new UpdateTeacherProfileRequest
            {
                LastName = LastName,
                FirstName = FirstName,
                MiddleName = MiddleName,
                Email = Email,
                PhoneNumber = PhoneNumber,
                University = University,
                Faculty = Faculty,
                Department = Department,
                Position = Position,
                AcademicDegree = AcademicDegree,
                AcademicTitle = AcademicTitle
            });

            if (updated is not null)
            {
                ShortName = updated.ShortName;
            }

            StatusMessage = "Профиль сохранён.";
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
}
