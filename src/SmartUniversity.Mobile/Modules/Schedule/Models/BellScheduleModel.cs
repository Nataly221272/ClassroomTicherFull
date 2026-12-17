namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class BellScheduleModel
{
    public int Id { get; set; }
    public short PairNumber { get; set; }
    public TimeOnly StartsAt { get; set; }
    public TimeOnly EndsAt { get; set; }
    public string? Name { get; set; }
    public bool IsActive { get; set; }
}
