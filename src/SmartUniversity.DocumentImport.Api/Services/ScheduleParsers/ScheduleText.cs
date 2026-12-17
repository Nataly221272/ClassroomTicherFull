using System.Globalization;
using System.Text.RegularExpressions;

namespace SmartUniversity.DocumentImport.Api.Services.ScheduleParsers;

public static class ScheduleText
{
    private static readonly Dictionary<string, int> Months = new(StringComparer.Ordinal)
    {
        ["января"] = 1, ["февраля"] = 2, ["марта"] = 3, ["апреля"] = 4,
        ["мая"] = 5, ["июня"] = 6, ["июля"] = 7, ["августа"] = 8,
        ["сентября"] = 9, ["октября"] = 10, ["ноября"] = 11, ["декабря"] = 12
    };

    public static string Norm(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new System.Text.StringBuilder(value.Length);
        foreach (var ch in value.Trim().ToLowerInvariant())
        {
            var current = ch == 'ё' ? 'е' : ch;
            builder.Append(char.IsLetterOrDigit(current) ? current : ' ');
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool TryDate(string? text, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var source = text.Trim();
        foreach (var token in source.Split([' ', '\n', '\t', ','], StringSplitOptions.RemoveEmptyEntries))
        {
            if (DateOnly.TryParseExact(token, ["dd.MM.yyyy", "d.M.yyyy", "dd.MM.yy", "d.M.yy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                if (date.Year < 100)
                {
                    date = new DateOnly(2000 + date.Year, date.Month, date.Day);
                }

                return true;
            }
        }

        var parts = Norm(source).Split(' ');
        if (parts.Length >= 3
            && int.TryParse(parts[0], out var day)
            && Months.TryGetValue(parts[1], out var month)
            && int.TryParse(parts[2], out var year))
        {
            try
            {
                date = new DateOnly(year < 100 ? 2000 + year : year, month, day);
                return true;
            }
            catch
            {
                return false;
            }
        }

        return false;
    }

    public static bool TryTimeRange(string? text, out TimeOnly start, out TimeOnly end)
    {
        start = default;
        end = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var match = Regex.Match(text, @"(\d{1,2})[:.](\d{2})\s*[-–—]\s*(\d{1,2})[:.](\d{2})");
        if (!match.Success)
        {
            return false;
        }

        if (!TryClock(match.Groups[1].Value, match.Groups[2].Value, out start)
            || !TryClock(match.Groups[3].Value, match.Groups[4].Value, out end))
        {
            return false;
        }

        return end > start;
    }

    public static short? Pair(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var match = Regex.Match(text.Trim(), @"^(\d{1,2})");
        if (!match.Success || !short.TryParse(match.Groups[1].Value, out var number) || number is < 1 or > 20)
        {
            return null;
        }

        return number;
    }

    public static int? Day(string? text)
    {
        var n = Norm(text);
        if (n.Length == 0)
        {
            return null;
        }

        if (n.StartsWith("понедельник", StringComparison.Ordinal) || n == "пн") return (int)DayOfWeek.Monday;
        if (n.StartsWith("вторник", StringComparison.Ordinal) || n == "вт") return (int)DayOfWeek.Tuesday;
        if (n.StartsWith("сред", StringComparison.Ordinal) || n == "ср") return (int)DayOfWeek.Wednesday;
        if (n.StartsWith("четверг", StringComparison.Ordinal) || n == "чт") return (int)DayOfWeek.Thursday;
        if (n.StartsWith("пятниц", StringComparison.Ordinal) || n == "пт") return (int)DayOfWeek.Friday;
        if (n.StartsWith("суббот", StringComparison.Ordinal) || n == "сб") return (int)DayOfWeek.Saturday;
        if (n.StartsWith("воскресен", StringComparison.Ordinal) || n == "вс") return (int)DayOfWeek.Sunday;
        return null;
    }

    public static string? HeaderKind(string? text)
    {
        var n = Norm(text);
        if (n.Length == 0)
        {
            return null;
        }

        if (n is "дата" or "число" or "date") return "date";
        if (n is "день" or "день недели" or "day") return "day";
        if (n.Contains("пар", StringComparison.Ordinal) || n is "номер" or "pair") return "pair";
        if (n.Contains("время", StringComparison.Ordinal) || n is "time") return "time";
        if (n.Contains("дисциплин", StringComparison.Ordinal) || n.Contains("предмет", StringComparison.Ordinal) || n is "subject") return "subject";
        if (n.Contains("вид", StringComparison.Ordinal) || n is "тип" or "type") return "type";
        if (n.Contains("групп", StringComparison.Ordinal) || n is "group") return "group";
        if (n.Contains("аудитор", StringComparison.Ordinal) || n is "ауд" or "кабинет" or "room") return "room";
        if (n.Contains("корпус", StringComparison.Ordinal) || n is "building") return "building";
        if (n.Contains("преподав", StringComparison.Ordinal) || n is "фио" or "teacher") return "teacher";
        if (n.Contains("числ", StringComparison.Ordinal) || n is "numerator") return "numerator";
        if (n.Contains("знам", StringComparison.Ordinal) || n is "denominator") return "denominator";
        return null;
    }

    public static bool IsGroupCode(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return Regex.IsMatch(text.Trim(), @"^[\p{L}]{1,12}-?\d{1,3}[\p{L}]?$");
    }

    public static List<string> Groups(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        return text.Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.Length is > 0 and <= 40)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .ToList();
    }

    public static (string? Room, string? Building) SplitRoom(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return (null, null);
        }

        var source = text.Trim();
        var match = Regex.Match(source, @"^(?:корпус|к)\.?\s*(\d+)\s*[,/-]\s*(\d+\w*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (match.Success)
        {
            return (match.Groups[2].Value, "Корпус " + match.Groups[1].Value);
        }

        return (source, null);
    }

    public static string? LessonType(string? text)
    {
        var n = Norm(text);
        if (n.Length == 0)
        {
            return null;
        }

        if (n.Contains("лекц", StringComparison.Ordinal) || n.Contains("lecture", StringComparison.Ordinal)) return "Лекция";
        if (n.Contains("практ", StringComparison.Ordinal) || n.Contains("practice", StringComparison.Ordinal)) return "Практика";
        if (n.Contains("лаб", StringComparison.Ordinal) || n.Contains("laboratory", StringComparison.Ordinal)) return "Лабораторная";
        if (n.Contains("консульт", StringComparison.Ordinal)) return "Консультация";
        if (n.Contains("экзам", StringComparison.Ordinal) || n.Contains("зачет", StringComparison.Ordinal) || n.Contains("зачёт", StringComparison.Ordinal)) return "Экзамен";
        return text!.Trim();
    }

    public static string? LessonTypeCode(string? text)
    {
        var name = LessonType(text);
        return name switch
        {
            "Лекция" => "Lecture",
            "Практика" => "Practice",
            "Лабораторная" => "Laboratory",
            "Консультация" => "Consultation",
            "Экзамен" => "Exam",
            null => null,
            _ => "Other"
        };
    }

    public static bool IsExamWord(string? text)
    {
        var n = Norm(text);
        return n.Contains("экзам", StringComparison.Ordinal)
            || n.Contains("зачет", StringComparison.Ordinal)
            || n.Contains("консульт", StringComparison.Ordinal);
    }

    public static int WeekIndex(DateOnly origin, DateOnly date)
    {
        var delta = date.DayNumber - origin.DayNumber;
        return delta >= 0 ? delta / 7 : -((-delta + 6) / 7);
    }

    public static bool IsNumeratorWeek(DateOnly origin, DateOnly date)
    {
        var mod = WeekIndex(origin, date) % 2;
        if (mod < 0)
        {
            mod += 2;
        }

        return mod == 0;
    }

    public static void ApplyBell(LessonDraft draft, IReadOnlyList<BellPair> bells)
    {
        if (draft.Start is not null || draft.PairNumber is null)
        {
            return;
        }

        var bell = bells.FirstOrDefault(x => x.PairNumber == draft.PairNumber);
        if (bell is null)
        {
            return;
        }

        draft.Start = bell.StartsAt;
        draft.End = bell.EndsAt;
    }

    private static bool TryClock(string hourText, string minuteText, out TimeOnly time)
    {
        time = default;
        if (!int.TryParse(hourText, out var hour) || !int.TryParse(minuteText, out var minute))
        {
            return false;
        }

        if (hour is < 0 or > 23 || minute is < 0 or > 59)
        {
            return false;
        }

        time = new TimeOnly(hour, minute);
        return true;
    }
}

public sealed class BellPair
{
    public short PairNumber { get; init; }
    public TimeOnly StartsAt { get; init; }
    public TimeOnly EndsAt { get; init; }
}

public sealed class LessonDraft
{
    public string? TeacherRaw { get; set; }
    public DateOnly? Date { get; set; }
    public int? DayOfWeek { get; set; }
    public short? PairNumber { get; set; }
    public TimeOnly? Start { get; set; }
    public TimeOnly? End { get; set; }
    public string? Subject { get; set; }
    public string? LessonType { get; set; }
    public List<string> Groups { get; } = [];
    public string? Room { get; set; }
    public string? Building { get; set; }
    public string? Comment { get; set; }
    public string OriginalText { get; set; } = string.Empty;
    public int? PageNumber { get; set; }
    public string? SourcePosition { get; set; }
    public string WeekKind { get; set; } = "Any";
    public double? OcrConfidence { get; set; }
    public int SourceRow { get; set; }
}

public sealed class ParseContext
{
    public DateOnly? PeriodFrom { get; init; }
    public DateOnly? PeriodTo { get; init; }
    public DateOnly? AcademicWeekStart { get; init; }
    public IReadOnlyList<BellPair> Bells { get; init; } = [];
}

public sealed class ParseOutcome
{
    public string TemplateType { get; init; } = string.Empty;
    public List<LessonDraft> Lessons { get; } = [];
    public List<string> Warnings { get; } = [];
}
