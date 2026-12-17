using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Contracts.Auth;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Identity.Services;

namespace SmartUniversity.Mobile.Modules.Identity.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IdentityApiService _identity;

    [ObservableProperty] private string login = string.Empty;
    [ObservableProperty] private string password = string.Empty;
    [ObservableProperty] private bool isPasswordHidden = true;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string? errorMessage;

    public LoginViewModel(IdentityApiService identity)
    {
        _identity = identity;
    }

    public string PasswordToggleText => IsPasswordHidden ? "Показать" : "Скрыть";

    partial void OnIsPasswordHiddenChanged(bool value) => OnPropertyChanged(nameof(PasswordToggleText));

    [RelayCommand]
    private void TogglePassword() => IsPasswordHidden = !IsPasswordHidden;

    [RelayCommand]
    private async Task GoRegisterAsync() => await Shell.Current.GoToAsync("//register");

    [RelayCommand]
    private async Task SignInAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = null;
        if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Введите логин (или email) и пароль.";
            return;
        }

        try
        {
            IsBusy = true;
            await _identity.LoginAsync(new LoginRequest { Login = Login.Trim(), Password = Password });
            await Shell.Current.GoToAsync("//main/home");
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось выполнить вход.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
