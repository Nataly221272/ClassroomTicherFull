namespace SmartUniversity.Identity.Api.Data.Entities;

public sealed class TeacherProfile
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string ShortName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? University { get; set; }
    public string? Faculty { get; set; }
    public string? Department { get; set; }
    public string? Position { get; set; }
    public string? AcademicDegree { get; set; }
    public string? AcademicTitle { get; set; }
    public string? PhotoPath { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public static string BuildShortName(string lastName, string firstName, string? middleName)
    {
        var parts = new List<string> { lastName.Trim() };

        if (!string.IsNullOrWhiteSpace(firstName))
        {
            parts.Add($"{char.ToUpperInvariant(firstName.Trim()[0])}.");
        }

        if (!string.IsNullOrWhiteSpace(middleName))
        {
            parts.Add($"{char.ToUpperInvariant(middleName.Trim()[0])}.");
        }

        return string.Join(' ', parts);
    }
}
