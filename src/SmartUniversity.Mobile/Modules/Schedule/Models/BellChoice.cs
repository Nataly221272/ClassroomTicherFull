namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class BellChoice
{
    public string Title { get; init; } = string.Empty;
    public short? PairNumber { get; init; }
    public TimeOnly? Start { get; init; }
    public TimeOnly? End { get; init; }
}
