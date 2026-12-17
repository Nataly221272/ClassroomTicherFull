namespace SmartUniversity.Schedule.Api.Models;

public sealed class LessonSeries
{
    public Guid Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string Repeat { get; set; } = RecurrenceKinds.Weekly;
    public string DaysOfWeek { get; set; } = string.Empty;
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
    public DateOnly? AcademicWeekStart { get; set; }
    public int? BellScheduleId { get; set; }
    public BellSchedule? BellSchedule { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int UtcOffsetMinutes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}
