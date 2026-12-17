namespace SmartUniversity.Schedule.Api.Models;

public sealed class Lesson
{
    public Guid Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public int LessonTypeId { get; set; }
    public LessonType LessonType { get; set; } = null!;
    public Guid ClassroomId { get; set; }
    public Classroom Classroom { get; set; } = null!;
    public int? BellScheduleId { get; set; }
    public BellSchedule? BellSchedule { get; set; }
    public DateOnly LessonDate { get; set; }
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public string? Topic { get; set; }
    public string? Notes { get; set; }
    public string? ExternalId { get; set; }
    public DateTimeOffset? ImportedAt { get; set; }
    public DateTimeOffset? ManuallyEditedAt { get; set; }
    public string Status { get; set; } = "Scheduled";
    public Guid? SeriesId { get; set; }
    public LessonSeries? Series { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<LessonGroup> LessonGroups { get; set; } = new List<LessonGroup>();
    public ICollection<LessonChangeHistory> ChangeHistory { get; set; } = new List<LessonChangeHistory>();
}
