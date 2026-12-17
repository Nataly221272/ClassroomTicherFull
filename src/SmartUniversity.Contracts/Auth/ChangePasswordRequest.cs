using System.ComponentModel.DataAnnotations;

namespace SmartUniversity.Contracts.Auth;

public sealed class ChangePasswordRequest
{
    [Required(ErrorMessage = "Текущий пароль обязателен.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Новый пароль обязателен.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Новый пароль должен содержать не менее 6 символов.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Подтверждение пароля обязательно.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Новый пароль и подтверждение не совпадают.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}
