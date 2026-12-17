using System.Windows.Input;
using SmartUniversity.Mobile.Modules.Schedule;

namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class LessonCardItem
{
    public Guid Id { get; init; }
    public string IdText { get; init; } = string.Empty;
    public string PairText { get; init; } = string.Empty;
    public string TimeText { get; init; } = string.Empty;
    public string SubjectText { get; init; } = string.Empty;
    public string TypeText { get; init; } = string.Empty;
    public string GroupsText { get; init; } = string.Empty;
    public string RoomText { get; init; } = string.Empty;
    public string BuildingText { get; init; } = string.Empty;
    public string StatusText { get; init; } = string.Empty;
    public Color Accent { get; init; } = Colors.Gray;
    public TextDecorations SubjectDecorations { get; init; }
    public double CardOpacity { get; init; } = 1;
    public ICommand? SelectCommand { get; init; }

    public static LessonCardItem From(LessonModel lesson, ICommand? select)
    {
        var groups = lesson.Groups
            .Select(x => x.GroupName)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .ToList();
        var cancelled = lesson.Status == "Cancelled";
        return new LessonCardItem
        {
            Id = lesson.Id,
            IdText = lesson.Id.ToString("D"),
            PairText = ScheduleText.Pair(lesson.PairNumber, lesson.PairName),
            TimeText = ScheduleText.TimeRange(lesson.StartsAt, lesson.EndsAt),
            SubjectText = string.IsNullOrWhiteSpace(lesson.SubjectName) ? "Дисциплина не указана" : lesson.SubjectName,
            TypeText = ScheduleText.TypeName(lesson.LessonTypeName, lesson.LessonTypeCode),
            GroupsText = groups.Count == 0 ? "Группы не указаны" : $"Группы: {string.Join(", ", groups)}",
            RoomText = string.IsNullOrWhiteSpace(lesson.Room) ? "Аудитория не указана" : $"Аудитория: {lesson.Room}",
            BuildingText = string.IsNullOrWhiteSpace(lesson.Building) ? "Корпус не указан" : $"Корпус: {lesson.Building}",
            StatusText = $"Статус: {ScheduleText.Status(lesson.Status)}",
            Accent = ScheduleText.Accent(lesson.LessonTypeCode),
            SubjectDecorations = cancelled ? TextDecorations.Strikethrough : TextDecorations.None,
            CardOpacity = cancelled ? 0.65 : 1,
            SelectCommand = select
        };
    }
}
