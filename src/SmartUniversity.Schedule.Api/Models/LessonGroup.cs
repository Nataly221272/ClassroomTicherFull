namespace SmartUniversity.Schedule.Api.Models;

public sealed class LessonGroup
{
    public Guid LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public Guid StudentGroupId { get; set; }
    public StudentGroup StudentGroup { get; set; } = null!;
}
