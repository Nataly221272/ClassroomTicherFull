namespace SmartUniversity.Schedule.Api.Models;

public sealed class StudentGroup
{
    public Guid Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public short? Course { get; set; }
    public string? Faculty { get; set; }
    public string? Specialty { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<LessonGroup> LessonGroups { get; set; } = new List<LessonGroup>();
}
