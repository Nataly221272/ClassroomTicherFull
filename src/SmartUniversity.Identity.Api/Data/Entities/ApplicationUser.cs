using Microsoft.AspNetCore.Identity;

namespace SmartUniversity.Identity.Api.Data.Entities;

public sealed class ApplicationUser : IdentityUser
{
    public TeacherProfile? Profile { get; set; }
    public UserSettings? Settings { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
