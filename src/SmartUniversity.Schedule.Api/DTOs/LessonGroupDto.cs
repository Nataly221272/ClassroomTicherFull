namespace SmartUniversity.Schedule.Api.DTOs;

public sealed class LessonGroupDto
{
    public Guid LessonId { get; set; }
    public Guid StudentGroupId { get; set; }
    public string? GroupName { get; set; }
}
