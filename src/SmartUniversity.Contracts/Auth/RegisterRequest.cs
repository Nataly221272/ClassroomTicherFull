using System.ComponentModel.DataAnnotations;

namespace SmartUniversity.Contracts.Auth;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Логин обязателен.")]
    [StringLength(64, MinimumLength = 3, ErrorMessage = "Логин должен содержать от 3 до 64 символов.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Электронная почта обязательна.")]
    [EmailAddress(ErrorMessage = "Некорректный адрес электронной почты.")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пароль обязателен.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль должен содержать не менее 6 символов.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Подтверждение пароля обязательно.")]
    [Compare(nameof(Password), ErrorMessage = "Пароль и подтверждение не совпадают.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Фамилия обязательна.")]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Имя обязательно.")]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? MiddleName { get; set; }
}
