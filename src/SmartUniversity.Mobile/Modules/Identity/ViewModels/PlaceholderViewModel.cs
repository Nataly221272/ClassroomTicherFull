using CommunityToolkit.Mvvm.ComponentModel;

namespace SmartUniversity.Mobile.Modules.Identity.ViewModels;

[QueryProperty(nameof(Title), "title")]
public partial class PlaceholderViewModel : ObservableObject
{
    [ObservableProperty] private string title = "Модуль";
    public string Message => "Модуль находится в разработке";
}
