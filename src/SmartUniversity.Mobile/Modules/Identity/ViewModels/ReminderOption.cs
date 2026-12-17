namespace SmartUniversity.Mobile.Modules.Identity.ViewModels;

public sealed class ReminderOption
{
    public int Minutes { get; init; }
    public string Title { get; init; } = string.Empty;

    public override string ToString() => Title;
}
