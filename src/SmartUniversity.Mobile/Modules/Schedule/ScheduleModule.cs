using SmartUniversity.Mobile.Core.Navigation;
using SmartUniversity.Mobile.Modules.Schedule.Services;
using SmartUniversity.Mobile.Modules.Schedule.ViewModels;
using SmartUniversity.Mobile.Modules.Schedule.Views;

namespace SmartUniversity.Mobile.Modules.Schedule;

public sealed class ScheduleModule : IAppModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<ScheduleCache>();
        services.AddSingleton<ScheduleApiService>();
        services.AddSingleton<ILessonReminders, LessonReminderService>();
        services.AddSingleton<ScheduleFeed>();
        services.AddTransient<ScheduleHomeViewModel>();
        services.AddTransient<DayViewModel>();
        services.AddTransient<WeekViewModel>();
        services.AddTransient<LessonDetailsViewModel>();
        services.AddTransient<LessonFormViewModel>();
        services.AddTransient<ImportHistoryViewModel>();

        services.AddTransient<DayPage>();
        services.AddTransient<WeekPage>();
        services.AddTransient<LessonDetailsPage>();
        services.AddTransient<LessonCreatePage>();
        services.AddTransient<LessonEditPage>();
        services.AddTransient<ImportHistoryPage>();
    }

    public void RegisterRoutes()
    {
        Routing.RegisterRoute(ScheduleRoutes.Day, typeof(DayPage));
        Routing.RegisterRoute(ScheduleRoutes.Week, typeof(WeekPage));
        Routing.RegisterRoute(ScheduleRoutes.Lesson, typeof(LessonDetailsPage));
        Routing.RegisterRoute(ScheduleRoutes.Create, typeof(LessonCreatePage));
        Routing.RegisterRoute(ScheduleRoutes.Edit, typeof(LessonEditPage));
        Routing.RegisterRoute(ScheduleRoutes.Imports, typeof(ImportHistoryPage));
    }
}
