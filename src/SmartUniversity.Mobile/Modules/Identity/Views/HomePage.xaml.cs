using SmartUniversity.Mobile.Modules.Identity.ViewModels;

namespace SmartUniversity.Mobile.Modules.Identity.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;

    public HomePage()
    {
        InitializeComponent();
        _viewModel = Resolve<HomeViewModel>();
        BindingContext = _viewModel;
    }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }

    private static T Resolve<T>() where T : class
        => IPlatformApplication.Current?.Services.GetService<T>()
           ?? throw new InvalidOperationException($"Сервис {typeof(T).Name} не зарегистрирован.");
}
