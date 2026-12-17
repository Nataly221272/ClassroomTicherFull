using System.ComponentModel.DataAnnotations;

namespace SmartUniversity.Contracts.Auth;

public sealed class LogoutRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
