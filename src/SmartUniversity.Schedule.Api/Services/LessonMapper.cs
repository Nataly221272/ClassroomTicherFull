using System.Text.Json;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

internal static class LessonMapper
{
    public static LessonDto ToDto(Lesson lesson) => new()
    {
        Id = lesson.Id,
        OwnerUserId = lesson.OwnerUserId,
        SubjectId = lesson.SubjectId,
        SubjectName = lesson.Subject?.Name,
        LessonTypeId = lesson.LessonTypeId,
        LessonTypeCode = lesson.LessonType?.Code,
        LessonTypeName = lesson.LessonType?.Name,
        ClassroomId = lesson.ClassroomId,
        Room = lesson.Classroom?.Room,
        Building = string.IsNullOrEmpty(lesson.Classroom?.Building) ? null : lesson.Classroom!.Building,
        BellScheduleId = lesson.BellScheduleId,
        PairNumber = lesson.BellSchedule?.PairNumber,
        PairName = lesson.BellSchedule?.Name,
        SeriesId = lesson.SeriesId,
        LessonDate = lesson.LessonDate,
        StartsAt = lesson.StartsAt,
        EndsAt = lesson.EndsAt,
        Topic = lesson.Topic,
        Notes = lesson.Notes,
        ExternalId = lesson.ExternalId,
        Status = lesson.Status,
        CreatedAt = lesson.CreatedAt,
        UpdatedAt = lesson.UpdatedAt,
        Groups = lesson.LessonGroups
            .OrderBy(x => x.StudentGroup?.Name)
            .Select(x => new LessonGroupDto
            {
                LessonId = lesson.Id,
                StudentGroupId = x.StudentGroupId,
                GroupName = x.StudentGroup?.Name
            })
            .ToList()
    };

    public static string ConflictDetail(Lesson other)
    {
        var name = string.IsNullOrWhiteSpace(other.Subject?.Name) ? "другое занятие" : other.Subject!.Name;
        var when = other.StartsAt is null
            ? other.LessonDate.ToString("dd.MM.yyyy")
            : $"{other.StartsAt:dd.MM.yyyy HH:mm}–{other.EndsAt:HH:mm}";
        return $"Время пересекается с занятием «{name}» ({when}).";
    }

    public static string ConflictDetailList(IReadOnlyList<Lesson> conflicts)
    {
        if (conflicts.Count == 0)
        {
            return "Время пересекается с другим занятием.";
        }

        if (conflicts.Count == 1)
        {
            return ConflictDetail(conflicts[0]);
        }

        return $"Время пересекается с {conflicts.Count} занятиями. {ConflictDetail(conflicts[0])}";
    }

    public static IReadOnlyList<Lesson> Distinct(IEnumerable<Lesson> conflicts) =>
        conflicts.GroupBy(x => x.Id).Select(x => x.First()).OrderBy(x => x.StartsAt).ToList();

    public static string ToJson(Lesson lesson) => JsonSerializer.Serialize(Snapshot(lesson), SnapshotJson);

    public static LessonSnapshot Snapshot(Lesson lesson) => new()
    {
        LessonDate = lesson.LessonDate,
        StartsAt = lesson.StartsAt,
        EndsAt = lesson.EndsAt,
        SubjectName = lesson.Subject?.Name,
        LessonTypeCode = lesson.LessonType?.Code,
        Room = lesson.Classroom?.Room,
        Building = string.IsNullOrEmpty(lesson.Classroom?.Building) ? null : lesson.Classroom!.Building,
        PairNumber = lesson.BellSchedule?.PairNumber,
        PairName = lesson.BellSchedule?.Name,
        Topic = lesson.Topic,
        Notes = lesson.Notes,
        ExternalId = lesson.ExternalId,
        Status = lesson.Status,
        SeriesId = lesson.SeriesId,
        Groups = lesson.LessonGroups
            .Select(x => x.StudentGroup?.Name)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .OrderBy(x => x)
            .ToList()
    };

    private static readonly JsonSerializerOptions SnapshotJson = new(JsonSerializerDefaults.Web);
}

public sealed class LessonSnapshot
{
    public DateOnly LessonDate { get; set; }
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public string? SubjectName { get; set; }
    public string? LessonTypeCode { get; set; }
    public string? Room { get; set; }
    public string? Building { get; set; }
    public short? PairNumber { get; set; }
    public string? PairName { get; set; }
    public string? Topic { get; set; }
    public string? Notes { get; set; }
    public string? ExternalId { get; set; }
    public string? Status { get; set; }
    public Guid? SeriesId { get; set; }
    public IReadOnlyList<string> Groups { get; set; } = [];
}
