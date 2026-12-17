using SmartUniversity.Mobile.Core.Navigation;
using SmartUniversity.Mobile.Modules.Science.Services;
using SmartUniversity.Mobile.Modules.Science.ViewModels;

namespace SmartUniversity.Mobile.Modules.Science;

public sealed class ScienceModule : IAppModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<ScienceCache>();
        services.AddSingleton<ScienceApiService>();
        services.AddSingleton<ScienceFeed>();
        services.AddTransient<ScienceHomeViewModel>();
        services.AddTransient<PublicationListViewModel>();
        services.AddTransient<PublicationDetailsViewModel>();
        services.AddTransient<PublicationFormViewModel>();
        services.AddTransient<ScienceStatisticsViewModel>();
        services.AddTransient<ScienceReportViewModel>();
        services.AddTransient<ScienceImportViewModel>();
        services.AddTransient<ScienceDuplicatesViewModel>();
    }

    public void RegisterRoutes()
    {
        Routing.RegisterRoute(ScienceRoutes.List, typeof(PublicationListPage));
        Routing.RegisterRoute(ScienceRoutes.Details, typeof(PublicationDetailsPage));
        Routing.RegisterRoute(ScienceRoutes.Create, typeof(PublicationFormPage));
        Routing.RegisterRoute(ScienceRoutes.Edit, typeof(PublicationFormPage));
        Routing.RegisterRoute(ScienceRoutes.Statistics, typeof(StatisticsPage));
        Routing.RegisterRoute(ScienceRoutes.Report, typeof(ReportPage));
        Routing.RegisterRoute(ScienceRoutes.Imports, typeof(ImportHistoryPage));
        Routing.RegisterRoute(ScienceRoutes.Duplicates, typeof(DuplicatesPage));
    }
}

internal static class ScienceRoutes
{
    public const string List = "science-list";
    public const string Details = "science-work";
    public const string Create = "science-create";
    public const string Edit = "science-edit";
    public const string Statistics = "science-statistics";
    public const string Report = "science-report";
    public const string Imports = "science-imports";
    public const string Duplicates = "science-duplicates";

    public static string WithId(string route, Guid id) => $"{route}?id={id:D}";
}

internal static class SciencePages
{
    public static T Resolve<T>() where T : class
        => IPlatformApplication.Current?.Services.GetService<T>()
           ?? throw new InvalidOperationException($"Сервис {typeof(T).Name} не зарегистрирован.");
}
