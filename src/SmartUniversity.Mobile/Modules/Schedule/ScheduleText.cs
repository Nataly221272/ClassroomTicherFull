namespace SmartUniversity.Mobile.Modules.Schedule;

internal static class ScheduleText
{
    private static readonly string[] Months =
    [
        "января", "февраля", "марта", "апреля", "мая", "июня",
        "июля", "августа", "сентября", "октября", "ноября", "декабря"
    ];

    private static readonly string[] Weekdays =
    [
        "воскресенье", "понедельник", "вторник", "среда", "четверг", "пятница", "суббота"
    ];

    private static readonly string[] ShortWeekdays = ["Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб"];

    public static DateOnly Today() => DateOnly.FromDateTime(DateTime.Today);

    public static DateOnly StartOfWeek(DateOnly date)
    {
        var delta = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-delta);
    }

    public static string LongDate(DateOnly date) => $"{date.Day} {Months[date.Month - 1]} {date.Year}";

    public static string TodayLine(DateOnly today) => $"Сегодня, {LongDate(today)}";

    public static string DayTitle(DateOnly date) => $"{LongDate(date)}, {Weekdays[(int)date.DayOfWeek]}";

    public static string ShortWeekday(DateOnly date) => ShortWeekdays[(int)date.DayOfWeek];

    public static string WeekRange(DateOnly start)
    {
        var end = start.AddDays(6);
        if (start.Year == end.Year && start.Month == end.Month)
        {
            return $"{start.Day}–{end.Day} {Months[start.Month - 1]} {start.Year}";
        }

        if (start.Year == end.Year)
        {
            return $"{start.Day} {Months[start.Month - 1]} – {end.Day} {Months[end.Month - 1]} {start.Year}";
        }

        return $"{LongDate(start)} – {LongDate(end)}";
    }

    public static string Moment(DateTimeOffset value)
    {
        var local = value.ToLocalTime();
        return $"{local.Day} {Months[local.Month - 1]} {local.Year}, {local:HH:mm}";
    }

    public static string TimeRange(DateTimeOffset? start, DateTimeOffset? end)
    {
        if (start is null || end is null)
        {
            return "Время не указано";
        }

        return $"{start.Value:HH:mm}–{end.Value:HH:mm}";
    }

    public static string Pair(short? number, string? name)
    {
        if (number is null)
        {
            return "Пара не указана";
        }

        return string.IsNullOrWhiteSpace(name) ? $"Пара {number}" : $"Пара {number} · {name}";
    }

    public static string Status(string? status) => status switch
    {
        "Cancelled" => "Отменено",
        "Completed" => "Проведено",
        _ => "Запланировано"
    };

    public static string ImportStatus(string? status) => status switch
    {
        "Pending" => "Ожидает",
        "Processing" => "Обрабатывается",
        "Completed" => "Завершён",
        "Failed" => "Ошибка",
        _ => "Неизвестно"
    };

    public static string TypeName(string? name, string? code)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        return code switch
        {
            "Lecture" => "Лекция",
            "Practice" => "Практика",
            "Laboratory" => "Лабораторная",
            "Consultation" => "Консультация",
            "Exam" => "Экзамен",
            _ => "Вид не указан"
        };
    }

    public static Color Accent(string? code)
    {
        var key = code switch
        {
            "Lecture" => "BrandPrimary",
            "Practice" => "BrandAccent",
            "Laboratory" => "Success",
            "Consultation" => "TextSecondary",
            "Exam" => "Danger",
            _ => "TextSecondary"
        };
        return ColorOf(key, Color.FromArgb("#1F7A8C"));
    }

    public static Color ColorOf(string key, Color fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color)
        {
            return color;
        }

        return fallback;
    }

    public static Color ThemeColor(string lightKey, string darkKey, Color fallback)
    {
        var key = Application.Current?.RequestedTheme == AppTheme.Dark ? darkKey : lightKey;
        return ColorOf(key, fallback);
    }

    public static DateTimeOffset At(DateOnly date, TimeSpan time)
    {
        var local = date.ToDateTime(TimeOnly.FromTimeSpan(time));
        return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
    }
}
