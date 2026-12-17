using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartUniversity.Contracts.Profile;
using SmartUniversity.Identity.Api.Data;
using SmartUniversity.Identity.Api.Data.Entities;
using SmartUniversity.Identity.Api.Options;

namespace SmartUniversity.Identity.Api.Services;

public sealed class ProfileService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PhotoStorageOptions _photoOptions;
    private readonly IWebHostEnvironment _environment;

    public ProfileService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IOptions<PhotoStorageOptions> photoOptions,
        IWebHostEnvironment environment)
    {
        _db = db;
        _userManager = userManager;
        _photoOptions = photoOptions.Value;
        _environment = environment;
    }

    public async Task<TeacherProfileDto?> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var profile = await _db.TeacherProfiles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        return profile is null ? null : Map(profile);
    }

    public async Task<(TeacherProfileDto? Profile, IEnumerable<string> Errors)> UpdateAsync(
        string userId,
        UpdateTeacherProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var profile = await _db.TeacherProfiles.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (profile is null)
        {
            return (null, ["Профиль не найден."]);
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return (null, ["Пользователь не найден."]);
        }

        var email = request.Email.Trim();
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var existing = await _userManager.FindByEmailAsync(email);
            if (existing is not null && existing.Id != userId)
            {
                return (null, ["Электронная почта уже используется другим пользователем."]);
            }

            user.Email = email;
            user.NormalizedEmail = _userManager.NormalizeEmail(email);
            var updateUser = await _userManager.UpdateAsync(user);
            if (!updateUser.Succeeded)
            {
                return (null, updateUser.Errors.Select(e => e.Description));
            }
        }

        profile.LastName = request.LastName.Trim();
        profile.FirstName = request.FirstName.Trim();
        profile.MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();
        profile.ShortName = TeacherProfile.BuildShortName(profile.LastName, profile.FirstName, profile.MiddleName);
        profile.Email = email;
        profile.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        profile.University = Normalize(request.University);
        profile.Faculty = Normalize(request.Faculty);
        profile.Department = Normalize(request.Department);
        profile.Position = Normalize(request.Position);
        profile.AcademicDegree = Normalize(request.AcademicDegree);
        profile.AcademicTitle = Normalize(request.AcademicTitle);
        profile.UpdatedAt = DateTimeOffset.UtcNow;

        user.PhoneNumber = profile.PhoneNumber;
        await _userManager.UpdateAsync(user);
        await _db.SaveChangesAsync(cancellationToken);

        return (Map(profile), Array.Empty<string>());
    }

    public async Task<(TeacherProfileDto? Profile, string? Error)> UploadPhotoAsync(
        string userId,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0)
        {
            return (null, "Файл пуст.");
        }

        if (file.Length > _photoOptions.MaxFileSizeBytes)
        {
            return (null, $"Размер файла превышает {_photoOptions.MaxFileSizeBytes / (1024 * 1024)} МБ.");
        }

        if (!_photoOptions.AllowedContentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            return (null, "Допустимы только изображения JPEG, PNG или WEBP.");
        }

        var profile = await _db.TeacherProfiles.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (profile is null)
        {
            return (null, "Профиль не найден.");
        }

        var root = Path.Combine(_environment.ContentRootPath, _photoOptions.RootPath);
        Directory.CreateDirectory(root);

        DeletePhotoFile(profile.PhotoPath);

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            extension = file.ContentType switch
            {
                "image/png" => ".png",
                "image/webp" => ".webp",
                _ => ".jpg"
            };
        }

        var fileName = $"{userId}_{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var absolutePath = Path.Combine(root, fileName);

        await using (var stream = File.Create(absolutePath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        profile.PhotoPath = $"/uploads/photos/{fileName}";
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return (Map(profile), null);
    }

    public async Task<(TeacherProfileDto? Profile, string? Error)> DeletePhotoAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _db.TeacherProfiles.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (profile is null)
        {
            return (null, "Профиль не найден.");
        }

        DeletePhotoFile(profile.PhotoPath);
        profile.PhotoPath = null;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return (Map(profile), null);
    }

    private void DeletePhotoFile(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath))
        {
            return;
        }

        var relative = photoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var absolute = Path.Combine(_environment.ContentRootPath, "wwwroot", relative.Replace("wwwroot" + Path.DirectorySeparatorChar, string.Empty));
        if (relative.StartsWith("uploads", StringComparison.OrdinalIgnoreCase))
        {
            absolute = Path.Combine(_environment.ContentRootPath, "wwwroot", relative);
        }

        if (File.Exists(absolute))
        {
            File.Delete(absolute);
        }
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static TeacherProfileDto Map(TeacherProfile profile) => new()
    {
        Id = profile.Id,
        UserId = profile.UserId,
        LastName = profile.LastName,
        FirstName = profile.FirstName,
        MiddleName = profile.MiddleName,
        ShortName = profile.ShortName,
        Email = profile.Email,
        PhoneNumber = profile.PhoneNumber,
        University = profile.University,
        Faculty = profile.Faculty,
        Department = profile.Department,
        Position = profile.Position,
        AcademicDegree = profile.AcademicDegree,
        AcademicTitle = profile.AcademicTitle,
        PhotoUrl = profile.PhotoPath,
        CreatedAt = profile.CreatedAt,
        UpdatedAt = profile.UpdatedAt
    };
}
