namespace SmartUniversity.Schedule.Api.DTOs;

public sealed class StudentGroupDto
{
    public Guid Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public short? Course { get; set; }
    public string? Faculty { get; set; }
    public string? Specialty { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
