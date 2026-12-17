namespace SmartUniversity.Mobile.Modules.Schedule;

internal static class ScheduleRoutes
{
    public const string Day = "schedule-day";
    public const string Week = "schedule-week";
    public const string Lesson = "schedule-lesson";
    public const string Create = "schedule-create";
    public const string Edit = "schedule-edit";
    public const string Imports = "schedule-imports";

    public static string WithDate(string route, DateOnly date) => $"{route}?date={date:yyyy-MM-dd}";

    public static string WithId(string route, Guid id) => $"{route}?id={id:D}";
}
