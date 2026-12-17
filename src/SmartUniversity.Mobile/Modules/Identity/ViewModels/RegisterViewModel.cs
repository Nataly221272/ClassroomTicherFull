using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Contracts.Auth;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Identity.Services;

namespace SmartUniversity.Mobile.Modules.Identity.ViewModels;

public partial class RegisterViewModel : ObservableObject
{
    private readonly IdentityApiService _identity;

    [ObservableProperty] private string userName = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string password = string.Empty;
    [ObservableProperty] private string confirmPassword = string.Empty;
    [ObservableProperty] private string lastName = string.Empty;
    [ObservableProperty] private string firstName = string.Empty;
    [ObservableProperty] private string middleName = string.Empty;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string? errorMessage;

    public RegisterViewModel(IdentityApiService identity)
    {
        _identity = identity;
    }

    [RelayCommand]
    private async Task GoLoginAsync() => await Shell.Current.GoToAsync("//login");

    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = null;
        if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrWhiteSpace(Email)
            || string.IsNullOrWhiteSpace(Password) || string.IsNullOrWhiteSpace(LastName)
            || string.IsNullOrWhiteSpace(FirstName))
        {
            ErrorMessage = "Заполните обязательные поля.";
            return;
        }

        if (Password != ConfirmPassword)
        {
            ErrorMessage = "Пароль и подтверждение не совпадают.";
            return;
        }

        try
        {
            IsBusy = true;
            await _identity.RegisterAsync(new RegisterRequest
            {
                UserName = UserName.Trim(),
                Email = Email.Trim(),
                Password = Password,
                ConfirmPassword = ConfirmPassword,
                LastName = LastName.Trim(),
                FirstName = FirstName.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(MiddleName) ? null : MiddleName.Trim()
            });
            await Shell.Current.GoToAsync("//main/home");
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось зарегистрироваться.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
