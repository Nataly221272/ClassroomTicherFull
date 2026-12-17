using System.ComponentModel.DataAnnotations;

namespace SmartUniversity.Contracts.Profile;

public sealed class UpdateTeacherProfileRequest
{
    [Required(ErrorMessage = "Фамилия обязательна.")]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Имя обязательно.")]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? MiddleName { get; set; }

    [EmailAddress(ErrorMessage = "Некорректный адрес электронной почты.")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Некорректный номер телефона.")]
    [StringLength(32)]
    public string? PhoneNumber { get; set; }

    [StringLength(200)]
    public string? University { get; set; }

    [StringLength(200)]
    public string? Faculty { get; set; }

    [StringLength(200)]
    public string? Department { get; set; }

    [StringLength(200)]
    public string? Position { get; set; }

    [StringLength(200)]
    public string? AcademicDegree { get; set; }

    [StringLength(200)]
    public string? AcademicTitle { get; set; }
}
