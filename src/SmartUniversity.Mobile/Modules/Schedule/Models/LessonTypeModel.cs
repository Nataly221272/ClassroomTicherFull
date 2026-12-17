namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class LessonTypeModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}
