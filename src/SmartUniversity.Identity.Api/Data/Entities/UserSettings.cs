namespace SmartUniversity.Identity.Api.Data.Entities;

public sealed class UserSettings
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string Language { get; set; } = "ru";
    public string Theme { get; set; } = "System";
    public bool NotificationsEnabled { get; set; } = true;
    public int ReminderMinutesBeforeClass { get; set; } = 15;
}
