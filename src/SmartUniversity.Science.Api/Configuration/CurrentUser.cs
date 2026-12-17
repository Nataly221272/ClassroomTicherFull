using System.Security.Claims;

namespace SmartUniversity.Science.Api.Configuration;

public static class CurrentUser
{
    public const string TeacherRole = "Teacher";
    public const string AdministratorRole = "Administrator";

    public static string? Id(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? user.FindFirstValue("sub");

    public static bool IsAdministrator(ClaimsPrincipal user)
    {
        var roles = user.FindAll(ClaimTypes.Role).Select(x => x.Value)
            .Concat(user.FindAll("role").Select(x => x.Value));
        return roles.Any(role => string.Equals(role, AdministratorRole, StringComparison.OrdinalIgnoreCase));
    }
}

public sealed record Caller(string Id, bool IsAdministrator);
