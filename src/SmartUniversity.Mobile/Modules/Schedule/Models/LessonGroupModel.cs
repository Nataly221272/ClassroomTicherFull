namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class LessonGroupModel
{
    public Guid LessonId { get; set; }
    public Guid StudentGroupId { get; set; }
    public string? GroupName { get; set; }
}
