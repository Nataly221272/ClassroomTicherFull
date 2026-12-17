namespace SmartUniversity.Schedule.Api.Models;

public sealed class ScheduleSettings
{
    public Guid Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public DateOnly AcademicWeekStart { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
