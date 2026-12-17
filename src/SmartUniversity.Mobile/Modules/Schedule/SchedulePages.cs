namespace SmartUniversity.Mobile.Modules.Schedule;

internal static class SchedulePages
{
    public static T Resolve<T>() where T : class
        => IPlatformApplication.Current?.Services.GetService<T>()
           ?? throw new InvalidOperationException($"Сервис {typeof(T).Name} не зарегистрирован.");
}
