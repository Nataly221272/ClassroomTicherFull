namespace SmartUniversity.Schedule.Api.Models;

public sealed class LessonType
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}
