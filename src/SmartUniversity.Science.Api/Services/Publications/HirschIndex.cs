namespace SmartUniversity.Science.Api.Services.Publications;

public sealed record HirschResult(
    int? HIndex,
    bool IsReliable,
    bool IsPreliminary,
    int KnownCount,
    int TotalCount,
    string Message)
{
    public string Origin { get; init; } = "Calculated";
}

public static class HirschIndex
{
    public static HirschResult Calculate(IReadOnlyList<int?> citations)
    {
        var total = citations.Count;
        var known = new List<int>(total);
        foreach (var value in citations)
        {
            if (value is int count && count >= 0)
            {
                known.Add(count);
            }
        }

        if (known.Count == 0)
        {
            return new HirschResult(
                null,
                false,
                false,
                0,
                total,
                total == 0
                    ? "Нет публикаций для расчёта индекса Хирша."
                    : "Недостаточно данных: ни у одной публикации выбранного источника нет известного числа цитирований. Неизвестное значение не заменялось нулём.");
        }

        known.Sort(static (left, right) => right.CompareTo(left));
        var h = 0;
        for (var index = 0; index < known.Count; index++)
        {
            if (known[index] >= index + 1)
            {
                h = index + 1;
            }
            else
            {
                break;
            }
        }

        var preliminary = known.Count < total;
        var message = preliminary
            ? $"Предварительный локальный индекс Хирша по одному источнику: учтены {known.Count} из {total} публикаций. Неизвестные цитирования не считались нулём. Это не официальный показатель eLIBRARY."
            : "Локальный индекс Хирша рассчитан Science Service по одному источнику. Это не официальный показатель eLIBRARY.";
        return new HirschResult(h, !preliminary, preliminary, known.Count, total, message);
    }
}
