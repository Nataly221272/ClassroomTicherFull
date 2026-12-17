using System.ComponentModel.DataAnnotations;

namespace SmartUniversity.Contracts.Auth;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Логин или электронная почта обязательны.")]
    public string Login { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пароль обязателен.")]
    public string Password { get; set; } = string.Empty;
}
