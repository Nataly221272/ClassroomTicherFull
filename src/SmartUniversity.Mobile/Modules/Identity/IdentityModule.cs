using SmartUniversity.Mobile.Core.Navigation;
using SmartUniversity.Mobile.Modules.Identity.Services;
using SmartUniversity.Mobile.Modules.Identity.ViewModels;
using SmartUniversity.Mobile.Modules.Identity.Views;

namespace SmartUniversity.Mobile.Modules.Identity;

public sealed class IdentityModule : IAppModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<IdentityApiService>();
        services.AddTransient<WelcomeViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<ProfileViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<PlaceholderViewModel>();

        services.AddTransient<WelcomePage>();
        services.AddTransient<LoginPage>();
        services.AddTransient<RegisterPage>();
        services.AddTransient<HomePage>();
        services.AddTransient<ProfilePage>();
        services.AddTransient<SettingsPage>();
        services.AddTransient<PlaceholderPage>();
    }

    public void RegisterRoutes()
    {
        Routing.RegisterRoute("settings", typeof(SettingsPage));
        Routing.RegisterRoute("placeholder", typeof(PlaceholderPage));
        Routing.RegisterRoute("demo/sample", typeof(PlaceholderPage)); // пример подключения новой страницы
    }
}
