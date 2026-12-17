namespace SmartUniversity.Schedule.Api.DTOs;

public sealed class BellScheduleDto
{
    public int Id { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public short PairNumber { get; set; }
    public TimeOnly StartsAt { get; set; }
    public TimeOnly EndsAt { get; set; }
    public string? Name { get; set; }
    public bool IsActive { get; set; }
}
