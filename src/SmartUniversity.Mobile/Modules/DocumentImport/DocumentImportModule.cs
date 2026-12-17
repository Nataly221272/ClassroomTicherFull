using SmartUniversity.Mobile.Core.Navigation;
using SmartUniversity.Mobile.Modules.DocumentImport.Services;
using SmartUniversity.Mobile.Modules.DocumentImport.ViewModels;
using SmartUniversity.Mobile.Modules.DocumentImport.Views;

namespace SmartUniversity.Mobile.Modules.DocumentImport;

public sealed class DocumentImportModule : IAppModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<DocumentImportApiService>();
        services.AddTransient<ImportHomeViewModel>();
        services.AddTransient<ImportProcessingViewModel>();
        services.AddTransient<ImportResultViewModel>();
        services.AddTransient<ImportEditViewModel>();
        services.AddTransient<ImportConfirmViewModel>();
        services.AddTransient<ImportHistoryViewModel>();
        services.AddTransient<ImportHomePage>();
        services.AddTransient<ImportProcessingPage>();
        services.AddTransient<ImportResultPage>();
        services.AddTransient<ImportEditPage>();
        services.AddTransient<ImportConfirmPage>();
        services.AddTransient<ImportHistoryPage>();
    }

    public void RegisterRoutes()
    {
        Routing.RegisterRoute(DocumentImportRoutes.Home, typeof(ImportHomePage));
        Routing.RegisterRoute(DocumentImportRoutes.Processing, typeof(ImportProcessingPage));
        Routing.RegisterRoute(DocumentImportRoutes.Result, typeof(ImportResultPage));
        Routing.RegisterRoute(DocumentImportRoutes.Edit, typeof(ImportEditPage));
        Routing.RegisterRoute(DocumentImportRoutes.Confirm, typeof(ImportConfirmPage));
        Routing.RegisterRoute(DocumentImportRoutes.History, typeof(ImportHistoryPage));
    }
}
