using SmartUniversity.Mobile.Modules.Identity.ViewModels;

namespace SmartUniversity.Mobile.Modules.Identity.Views;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage()
    {
        InitializeComponent();
        _viewModel = Resolve<SettingsViewModel>();
        BindingContext = _viewModel;
    }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        if (_viewModel.LoadCommand.CanExecute(null))
        {
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }
    }

    private static T Resolve<T>() where T : class
        => IPlatformApplication.Current?.Services.GetService<T>()
           ?? throw new InvalidOperationException($"Сервис {typeof(T).Name} не зарегистрирован.");
}
