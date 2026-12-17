using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartUniversity.Mobile.Modules.Identity.ViewModels;

public partial class WelcomeViewModel : ObservableObject
{
    [RelayCommand]
    private async Task GoLoginAsync() => await Shell.Current.GoToAsync("//login");

    [RelayCommand]
    private async Task GoRegisterAsync() => await Shell.Current.GoToAsync("//register");
}
