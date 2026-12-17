namespace SmartUniversity.Schedule.Api.Models;

public sealed class Classroom
{
    public Guid Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string? Building { get; set; }
    public string Room { get; set; } = string.Empty;
    public int? Capacity { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}
