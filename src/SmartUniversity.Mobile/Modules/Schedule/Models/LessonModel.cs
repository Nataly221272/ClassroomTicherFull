namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class LessonModel
{
    public Guid Id { get; set; }
    public string? SubjectName { get; set; }
    public int LessonTypeId { get; set; }
    public string? LessonTypeCode { get; set; }
    public string? LessonTypeName { get; set; }
    public string? Room { get; set; }
    public string? Building { get; set; }
    public int? BellScheduleId { get; set; }
    public short? PairNumber { get; set; }
    public string? PairName { get; set; }
    public Guid? SeriesId { get; set; }
    public List<LessonGroupModel> Groups { get; set; } = [];
    public DateOnly LessonDate { get; set; }
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public string? Topic { get; set; }
    public string? Notes { get; set; }
    public string? ExternalId { get; set; }
    public string Status { get; set; } = "Scheduled";
}
