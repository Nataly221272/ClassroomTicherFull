using System.ComponentModel.DataAnnotations;

namespace SmartUniversity.Contracts.Settings;

public sealed class UserSettingsDto
{
    public string UserId { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(ru|en)$", ErrorMessage = "Поддерживаемые языки: ru, en.")]
    public string Language { get; set; } = "ru";

    [Required]
    [RegularExpression("^(Light|Dark|System)$", ErrorMessage = "Тема должна быть Light, Dark или System.")]
    public string Theme { get; set; } = "System";

    public bool NotificationsEnabled { get; set; } = true;

    [Range(0, 180, ErrorMessage = "Время напоминания должно быть от 0 до 180 минут.")]
    public int ReminderMinutesBeforeClass { get; set; } = 15;
}
