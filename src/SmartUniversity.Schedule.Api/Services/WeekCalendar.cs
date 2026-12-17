using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public static class WeekCalendar
{
    public static int WeekIndex(DateOnly origin, DateOnly date)
    {
        var delta = date.DayNumber - origin.DayNumber;
        return delta >= 0 ? delta / 7 : -((-delta + 6) / 7);
    }

    public static bool IsEvenWeek(DateOnly origin, DateOnly date)
    {
        var mod = WeekIndex(origin, date) % 2;
        if (mod < 0)
        {
            mod += 2;
        }

        return mod == 0;
    }

    public static List<DateOnly> Enumerate(
        string repeat,
        IReadOnlyCollection<DayOfWeek> days,
        DateOnly from,
        DateOnly to,
        DateOnly? academicWeekStart)
    {
        var selected = days.ToHashSet();
        var dates = new List<DateOnly>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (!selected.Contains(date.DayOfWeek) || !Matches(repeat, from, academicWeekStart, date))
            {
                continue;
            }

            dates.Add(date);
        }

        return dates;
    }

    private static bool Matches(string repeat, DateOnly seriesStart, DateOnly? academicWeekStart, DateOnly date) =>
        repeat switch
        {
            RecurrenceKinds.Weekly => true,
            RecurrenceKinds.Biweekly => IsEvenWeek(seriesStart, date),
            RecurrenceKinds.Numerator => academicWeekStart is DateOnly origin && IsEvenWeek(origin, date),
            RecurrenceKinds.Denominator => academicWeekStart is DateOnly origin && !IsEvenWeek(origin, date),
            _ => false
        };
}
