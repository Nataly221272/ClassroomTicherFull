namespace SmartUniversity.Schedule.Api.Models;

public static class LessonStatuses
{
    public const string Scheduled = "Scheduled";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";

    public static readonly string[] All = [Scheduled, Cancelled, Completed];

    public static bool BlocksTime(string status) => status is Scheduled or Completed;
}

public static class ChangeTypes
{
    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Cancelled = "Cancelled";
    public const string Restored = "Restored";
    public const string Deleted = "Deleted";
    public const string Imported = "Imported";
    public const string Completed = "Completed";
    public const string Rescheduled = "Rescheduled";
    public const string SeriesUpdated = "SeriesUpdated";
}

public static class RecurrenceKinds
{
    public const string Weekly = "Weekly";
    public const string Biweekly = "Biweekly";
    public const string Numerator = "Numerator";
    public const string Denominator = "Denominator";

    public static readonly string[] All = [Weekly, Biweekly, Numerator, Denominator];

    public static string? Canonical(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Weekly;
        }

        foreach (var kind in All)
        {
            if (string.Equals(kind, value.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return kind;
            }
        }

        return null;
    }

    public static bool UsesAcademicWeek(string kind) => kind is Numerator or Denominator;
}

public static class ImportOutcomes
{
    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Skipped = "Skipped";
    public const string Ambiguous = "Ambiguous";
    public const string Error = "Error";
}

public static class ScheduleRules
{
    public const int MaxRecurringOccurrences = 40;
    public const int MaxRecurringDays = 366;
    public const int MaxPeriodDays = 366;
    public const int MaxImportItems = 100;
    public const int MaxGroups = 20;
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(12);
    public const string ValidationTitle = "Некорректные данные";
    public const string NotFoundTitle = "Не найдено";
    public const string ConflictTitle = "Конфликт времени";
}
