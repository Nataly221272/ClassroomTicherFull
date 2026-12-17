using SmartUniversity.Mobile.Modules.Identity.ViewModels;

namespace SmartUniversity.Mobile.Modules.Identity.Views;

public partial class WelcomePage : ContentPage
{
    public WelcomePage()
    {
        InitializeComponent();
        BindingContext = Resolve<WelcomeViewModel>();
    }

    private static T Resolve<T>() where T : class
        => IPlatformApplication.Current?.Services.GetService<T>()
           ?? throw new InvalidOperationException($"Сервис {typeof(T).Name} не зарегистрирован.");
}
