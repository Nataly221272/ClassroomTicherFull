using SmartUniversity.DocumentImport.Api.Models;
using SmartUniversity.DocumentImport.Api.Services.DocumentReaders;

namespace SmartUniversity.DocumentImport.Api.Services.ScheduleParsers;

public interface IScheduleParser
{
    string TemplateType { get; }

    int Score(DocumentContent content);

    ParseOutcome Parse(DocumentContent content, ParseContext context);
}

public sealed class ScheduleParserSet(IEnumerable<IScheduleParser> parsers)
{
    private readonly IReadOnlyList<IScheduleParser> _parsers = parsers.ToList();

    public ParseOutcome Parse(DocumentContent content, ParseContext context, string? forced)
    {
        IScheduleParser parser;
        if (!string.IsNullOrWhiteSpace(forced))
        {
            parser = _parsers.FirstOrDefault(x => x.TemplateType == forced)
                ?? throw new DocumentReadException("Неизвестный шаблон расписания: " + forced);
        }
        else
        {
            parser = _parsers.OrderByDescending(x => x.Score(content)).First();
            if (parser.Score(content) == 0)
            {
                var empty = parser.Parse(content, context);
                empty.Warnings.Add("Шаблон расписания не определён. Проверьте таблицу или выберите шаблон вручную.");
                return empty;
            }
        }

        var outcome = parser.Parse(content, context);
        if (outcome.Lessons.Count > 100)
        {
            outcome.Lessons.RemoveRange(100, outcome.Lessons.Count - 100);
            outcome.Warnings.Add("Найдено больше 100 занятий. В результат вошли первые 100: Schedule принимает не больше 100 строк в одном пакете.");
        }

        return outcome;
    }
}

public sealed class DatedScheduleParser : IScheduleParser
{
    public string TemplateType => TemplateTypes.Dated;

    public int Score(DocumentContent content) => TableScan.Count(content, text => ScheduleText.TryDate(text, out _));

    public ParseOutcome Parse(DocumentContent content, ParseContext context)
    {
        var outcome = new ParseOutcome { TemplateType = TemplateType };
        foreach (var table in TableScan.Tables(content))
        {
            if (!TableScan.TryMap(table, out var header, out var map) || !map.ContainsKey("date"))
            {
                continue;
            }

            outcome.Lessons.AddRange(TableScan.ReadRows(table, header, map, context, session: false));
        }

        return outcome;
    }
}

public sealed class WeeklyScheduleParser : IScheduleParser
{
    public string TemplateType => TemplateTypes.Weekly;

    public int Score(DocumentContent content)
    {
        if (TableScan.Count(content, text => ScheduleText.TryDate(text, out _)) > 0)
        {
            return 0;
        }

        return TableScan.Count(content, text => ScheduleText.Day(text) is not null);
    }

    public ParseOutcome Parse(DocumentContent content, ParseContext context)
    {
        var outcome = new ParseOutcome { TemplateType = TemplateType };
        if (context.PeriodFrom is null || context.PeriodTo is null)
        {
            outcome.Warnings.Add("Для недельного расписания нужен период действия. Занятия сохранены без календарных дат.");
        }

        foreach (var table in TableScan.Tables(content))
        {
            if (!TableScan.TryMap(table, out var header, out var map) || !map.ContainsKey("day"))
            {
                continue;
            }

            foreach (var row in TableScan.ReadRows(table, header, map, context, session: false))
            {
                outcome.Lessons.AddRange(TableScan.Expand(row, context, numerator: null, outcome.Warnings));
            }
        }

        return outcome;
    }
}

public sealed class ParityScheduleParser : IScheduleParser
{
    public string TemplateType => TemplateTypes.Parity;

    public int Score(DocumentContent content)
    {
        var hits = 0;
        foreach (var table in TableScan.Tables(content))
        {
            foreach (var row in table.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    var kind = ScheduleText.HeaderKind(cell.Text);
                    if (kind is "numerator" or "denominator")
                    {
                        hits += 20;
                    }
                }
            }
        }

        return hits;
    }

    public ParseOutcome Parse(DocumentContent content, ParseContext context)
    {
        var outcome = new ParseOutcome { TemplateType = TemplateType };
        if (context.AcademicWeekStart is null)
        {
            outcome.Warnings.Add("Schedule не отдал дату начала учебной недели. Числитель и знаменатель не разложены по датам.");
        }

        if (context.PeriodFrom is null || context.PeriodTo is null)
        {
            outcome.Warnings.Add("Для числителя и знаменателя нужен период действия.");
        }

        foreach (var table in TableScan.Tables(content))
        {
            if (!TableScan.TryMap(table, out var header, out var map)
                || !map.ContainsKey("numerator")
                || !map.ContainsKey("denominator"))
            {
                continue;
            }

            foreach (var row in TableScan.ReadRows(table, header, map, context, session: false))
            {
                var cells = TableScan.CellMap(table.Rows[row.SourceRow]);
                var numerator = cells.GetValueOrDefault(map["numerator"]);
                var denominator = cells.GetValueOrDefault(map["denominator"]);
                if (!string.IsNullOrWhiteSpace(numerator))
                {
                    var copy = row.Copy();
                    copy.Subject = numerator.Trim();
                    copy.WeekKind = "Numerator";
                    outcome.Lessons.AddRange(TableScan.Expand(copy, context, numerator: true, outcome.Warnings));
                }

                if (!string.IsNullOrWhiteSpace(denominator))
                {
                    var copy = row.Copy();
                    copy.Subject = denominator.Trim();
                    copy.WeekKind = "Denominator";
                    outcome.Lessons.AddRange(TableScan.Expand(copy, context, numerator: false, outcome.Warnings));
                }
            }
        }

        return outcome;
    }
}

public sealed class ColumnGroupScheduleParser : IScheduleParser
{
    public string TemplateType => TemplateTypes.ColumnGroups;

    public int Score(DocumentContent content)
    {
        foreach (var table in TableScan.Tables(content))
        {
            foreach (var row in table.Rows)
            {
                var groups = row.Cells.Count(cell => !cell.HorizontalContinuation && ScheduleText.IsGroupCode(cell.Text));
                if (groups >= 2)
                {
                    return 80;
                }
            }
        }

        return 0;
    }

    public ParseOutcome Parse(DocumentContent content, ParseContext context)
    {
        var outcome = new ParseOutcome { TemplateType = TemplateType };
        var pageDate = TableScan.FirstDate(content);
        var pageDay = TableScan.FirstDay(content);
        foreach (var table in TableScan.Tables(content))
        {
            var header = table.Rows.FirstOrDefault(row => row.Cells.Count(cell => !cell.HorizontalContinuation && ScheduleText.IsGroupCode(cell.Text)) >= 2);
            if (header is null)
            {
                continue;
            }

            var groups = header.Cells.Where(cell => !cell.HorizontalContinuation && ScheduleText.IsGroupCode(cell.Text)).ToList();
            var map = TableScan.MapRow(header);
            foreach (var row in table.Rows.Where(x => x.Index > header.Index))
            {
                var cells = TableScan.CellMap(row);
                if (cells.Count == 0)
                {
                    continue;
                }

                foreach (var group in groups)
                {
                    var body = cells.GetValueOrDefault(group.Column);
                    if (string.IsNullOrWhiteSpace(body))
                    {
                        continue;
                    }

                    var draft = TableScan.FromLines(body);
                    draft.Groups.Add(group.Text.Trim());
                    draft.PageNumber = table.PageNumber;
                    draft.SourcePosition = $"p{table.PageNumber}-r{row.Index}-c{group.Column}";
                    draft.SourceRow = row.Index;
                    draft.OriginalText = body.Trim();
                    if (map.TryGetValue("pair", out var pairColumn))
                    {
                        draft.PairNumber = ScheduleText.Pair(cells.GetValueOrDefault(pairColumn));
                    }

                    if (map.TryGetValue("time", out var timeColumn) && ScheduleText.TryTimeRange(cells.GetValueOrDefault(timeColumn), out var start, out var end))
                    {
                        draft.Start = start;
                        draft.End = end;
                    }

                    if (map.TryGetValue("date", out var dateColumn) && ScheduleText.TryDate(cells.GetValueOrDefault(dateColumn), out var date))
                    {
                        draft.Date = date;
                    }
                    else
                    {
                        draft.Date = pageDate;
                    }

                    draft.DayOfWeek = map.TryGetValue("day", out var dayColumn)
                        ? ScheduleText.Day(cells.GetValueOrDefault(dayColumn)) ?? pageDay
                        : pageDay;
                    ScheduleText.ApplyBell(draft, context.Bells);
                    if (draft.Date is null && draft.DayOfWeek is not null)
                    {
                        outcome.Lessons.AddRange(TableScan.Expand(draft, context, numerator: null, outcome.Warnings));
                    }
                    else
                    {
                        outcome.Lessons.Add(draft);
                    }
                }
            }
        }

        return outcome;
    }
}

public sealed class SessionScheduleParser : IScheduleParser
{
    public string TemplateType => TemplateTypes.Session;

    public int Score(DocumentContent content) => TableScan.Count(content, ScheduleText.IsExamWord) * 5;

    public ParseOutcome Parse(DocumentContent content, ParseContext context)
    {
        var outcome = new ParseOutcome { TemplateType = TemplateType };
        foreach (var table in TableScan.Tables(content))
        {
            if (!TableScan.TryMap(table, out var header, out var map))
            {
                continue;
            }

            outcome.Lessons.AddRange(TableScan.ReadRows(table, header, map, context, session: true));
        }

        return outcome;
    }
}

internal static class TableScan
{
    public static IEnumerable<DocumentTable> Tables(DocumentContent content) => content.Pages.SelectMany(x => x.Tables);

    public static int Count(DocumentContent content, Func<string?, bool> probe)
    {
        var count = 0;
        foreach (var page in content.Pages)
        {
            foreach (var block in page.Blocks)
            {
                if (probe(block.Text))
                {
                    count++;
                }
            }

            foreach (var table in page.Tables)
            {
                foreach (var row in table.Rows)
                {
                    foreach (var cell in row.Cells)
                    {
                        if (!cell.HorizontalContinuation && probe(cell.Text))
                        {
                            count++;
                        }
                    }
                }
            }
        }

        return count;
    }

    public static bool TryMap(DocumentTable table, out int headerIndex, out Dictionary<string, int> map)
    {
        for (var i = 0; i < table.Rows.Count; i++)
        {
            var candidate = MapRow(table.Rows[i]);
            if (candidate.Count >= 2)
            {
                headerIndex = i;
                map = candidate;
                return true;
            }
        }

        headerIndex = -1;
        map = [];
        return false;
    }

    public static Dictionary<string, int> MapRow(DocumentRow row)
    {
        var map = new Dictionary<string, int>();
        foreach (var cell in row.Cells)
        {
            if (cell.HorizontalContinuation)
            {
                continue;
            }

            var kind = ScheduleText.HeaderKind(cell.Text);
            if (kind is not null && !map.ContainsKey(kind))
            {
                map[kind] = cell.Column;
            }
        }

        return map;
    }

    public static Dictionary<int, string> CellMap(DocumentRow row)
    {
        var map = new Dictionary<int, string>();
        foreach (var cell in row.Cells)
        {
            if (cell.HorizontalContinuation || string.IsNullOrWhiteSpace(cell.Text))
            {
                continue;
            }

            map[cell.Column] = cell.Text.Trim();
        }

        return map;
    }

    public static List<LessonDraft> ReadRows(DocumentTable table, int headerIndex, Dictionary<string, int> map, ParseContext context, bool session)
    {
        var lessons = new List<LessonDraft>();
        DateOnly? carriedDate = null;
        foreach (var row in table.Rows.Where(x => x.Index > headerIndex))
        {
            var cells = CellMap(row);
            if (cells.Count == 0)
            {
                continue;
            }

            var draft = new LessonDraft
            {
                PageNumber = table.PageNumber,
                SourcePosition = $"p{table.PageNumber}-r{row.Index}",
                SourceRow = row.Index,
                OriginalText = string.Join(" | ", cells.OrderBy(x => x.Key).Select(x => x.Value))
            };
            if (map.TryGetValue("date", out var dateColumn) && ScheduleText.TryDate(cells.GetValueOrDefault(dateColumn), out var date))
            {
                carriedDate = date;
            }

            draft.Date = carriedDate;
            if (map.TryGetValue("day", out var dayColumn))
            {
                draft.DayOfWeek = ScheduleText.Day(cells.GetValueOrDefault(dayColumn));
            }

            if (map.TryGetValue("pair", out var pairColumn))
            {
                draft.PairNumber = ScheduleText.Pair(cells.GetValueOrDefault(pairColumn));
            }

            if (map.TryGetValue("time", out var timeColumn) && ScheduleText.TryTimeRange(cells.GetValueOrDefault(timeColumn), out var start, out var end))
            {
                draft.Start = start;
                draft.End = end;
            }

            draft.Subject = Value(map, cells, "subject");
            draft.LessonType = ScheduleText.LessonType(Value(map, cells, "type"));
            draft.TeacherRaw = Value(map, cells, "teacher");
            if (map.TryGetValue("group", out var groupColumn))
            {
                draft.Groups.AddRange(ScheduleText.Groups(cells.GetValueOrDefault(groupColumn)));
            }

            var room = ScheduleText.SplitRoom(Value(map, cells, "room"));
            draft.Room = room.Room;
            draft.Building = Value(map, cells, "building") ?? room.Building;
            if (string.IsNullOrWhiteSpace(draft.Subject) && string.IsNullOrWhiteSpace(draft.TeacherRaw) && draft.PairNumber is null && draft.Start is null)
            {
                continue;
            }

            if (session && string.IsNullOrWhiteSpace(draft.LessonType) && ScheduleText.IsExamWord(draft.OriginalText))
            {
                draft.LessonType = "Экзамен";
            }

            ScheduleText.ApplyBell(draft, context.Bells);
            lessons.Add(draft);
        }

        return lessons;
    }

    public static IReadOnlyList<LessonDraft> Expand(LessonDraft row, ParseContext context, bool? numerator, List<string> warnings)
    {
        if (row.DayOfWeek is null || context.PeriodFrom is null || context.PeriodTo is null || context.PeriodTo < context.PeriodFrom)
        {
            return [row];
        }

        if (numerator is not null && context.AcademicWeekStart is null)
        {
            return [row];
        }

        var list = new List<LessonDraft>();
        for (var date = context.PeriodFrom.Value; date <= context.PeriodTo.Value; date = date.AddDays(1))
        {
            if ((int)date.DayOfWeek != row.DayOfWeek)
            {
                continue;
            }

            if (numerator is true && !ScheduleText.IsNumeratorWeek(context.AcademicWeekStart!.Value, date))
            {
                continue;
            }

            if (numerator is false && ScheduleText.IsNumeratorWeek(context.AcademicWeekStart!.Value, date))
            {
                continue;
            }

            var copy = row.Copy();
            copy.Date = date;
            copy.SourcePosition = row.SourcePosition + "-" + date.ToString("yyyyMMdd");
            list.Add(copy);
            if (list.Count >= 40)
            {
                warnings.Add("Для одной строки взяты первые 40 дат периода.");
                break;
            }
        }

        return list.Count == 0 ? [row] : list;
    }

    public static LessonDraft FromLines(string body)
    {
        var draft = new LessonDraft();
        foreach (var raw in body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (ScheduleText.LessonType(raw) is { } type && type is "Лекция" or "Практика" or "Лабораторная" or "Консультация" or "Экзамен" && ScheduleText.Norm(raw) == ScheduleText.Norm(type))
            {
                draft.LessonType = type;
                continue;
            }

            if (ScheduleText.TryTimeRange(raw, out var start, out var end))
            {
                draft.Start = start;
                draft.End = end;
                continue;
            }

            if (ScheduleText.Pair(raw) is short pair && raw.Trim().Length <= 2)
            {
                draft.PairNumber = pair;
                continue;
            }

            if (RegexRoom(raw) && draft.Subject is not null)
            {
                var room = ScheduleText.SplitRoom(raw);
                draft.Room = room.Room;
                draft.Building ??= room.Building;
                continue;
            }

            if (LooksLikePerson(raw) && draft.Subject is not null)
            {
                draft.TeacherRaw = raw;
                continue;
            }

            if (draft.Subject is null)
            {
                draft.Subject = raw;
            }
            else
            {
                draft.Comment = string.IsNullOrWhiteSpace(draft.Comment) ? raw : draft.Comment + "\n" + raw;
            }
        }

        return draft;
    }

    public static DateOnly? FirstDate(DocumentContent content)
    {
        foreach (var text in VisibleText(content))
        {
            if (ScheduleText.TryDate(text, out var date))
            {
                return date;
            }
        }

        return null;
    }

    public static int? FirstDay(DocumentContent content)
    {
        foreach (var text in VisibleText(content))
        {
            if (ScheduleText.Day(text) is int day)
            {
                return day;
            }
        }

        return null;
    }

    private static IEnumerable<string> VisibleText(DocumentContent content)
    {
        foreach (var page in content.Pages)
        {
            foreach (var block in page.Blocks)
            {
                yield return block.Text;
            }

            foreach (var table in page.Tables)
            {
                foreach (var row in table.Rows)
                {
                    foreach (var cell in row.Cells)
                    {
                        if (!cell.HorizontalContinuation && !string.IsNullOrWhiteSpace(cell.Text))
                        {
                            yield return cell.Text;
                        }
                    }
                }
            }
        }
    }

    private static string? Value(Dictionary<string, int> map, Dictionary<int, string> cells, string key) =>
        map.TryGetValue(key, out var column) ? cells.GetValueOrDefault(column) : null;

    private static bool RegexRoom(string text) =>
        System.Text.RegularExpressions.Regex.IsMatch(text.Trim(), @"^(\d{1,4}[\p{L}]?|(?:корпус|к)\.?\s*\d+\s*[,/-]\s*\d+\w*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private static bool LooksLikePerson(string text)
    {
        var parts = ScheduleText.Norm(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 && parts[0].Length >= 2 && parts.Skip(1).Any(x => x.Length <= 2);
    }
}

internal static class LessonDraftCopy
{
    public static LessonDraft Copy(this LessonDraft source)
    {
        var copy = new LessonDraft
        {
            TeacherRaw = source.TeacherRaw,
            Date = source.Date,
            DayOfWeek = source.DayOfWeek,
            PairNumber = source.PairNumber,
            Start = source.Start,
            End = source.End,
            Subject = source.Subject,
            LessonType = source.LessonType,
            Room = source.Room,
            Building = source.Building,
            Comment = source.Comment,
            OriginalText = source.OriginalText,
            PageNumber = source.PageNumber,
            SourcePosition = source.SourcePosition,
            WeekKind = source.WeekKind,
            OcrConfidence = source.OcrConfidence,
            SourceRow = source.SourceRow
        };
        copy.Groups.AddRange(source.Groups);
        return copy;
    }
}
