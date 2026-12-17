using Microsoft.Extensions.Logging;
using SmartUniversity.Mobile.Core.Authentication;
using SmartUniversity.Mobile.Core.Configuration;
using SmartUniversity.Mobile.Core.Navigation;
using SmartUniversity.Mobile.Core.Networking;

namespace SmartUniversity.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<IServiceEndpoints>(_ => ServiceEndpoints.CreateDefault());
        builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
        builder.Services.AddSingleton<AuthSession>();
        builder.Services.AddSingleton<IApiClient, ApiClient>();

        builder.Services.AddHttpClient("SmartUniversity", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        var modules = ModuleCatalog.CreateDefaultModules();
        foreach (var module in modules)
        {
            module.RegisterServices(builder.Services);
        }

        builder.Services.AddSingleton(modules);

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();

        foreach (var module in modules)
        {
            module.RegisterRoutes();
        }

        return app;
    }
}
