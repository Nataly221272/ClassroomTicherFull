using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartUniversity.Contracts.Auth;
using SmartUniversity.Identity.Api.Data;
using SmartUniversity.Identity.Api.Data.Entities;

namespace SmartUniversity.Identity.Api.Services;

public sealed class AuthService
{
    public const string TeacherRole = "Teacher";
    public const string AdministratorRole = "Administrator";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;
    private readonly TokenService _tokenService;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db,
        TokenService tokenService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _db = db;
        _tokenService = tokenService;
    }

    public async Task<(AuthResponse? Response, IEnumerable<string> Errors)> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingByName = await _userManager.FindByNameAsync(request.UserName);
        if (existingByName is not null)
        {
            return (null, ["Пользователь с таким логином уже существует."]);
        }

        var existingByEmail = await _userManager.FindByEmailAsync(request.Email);
        if (existingByEmail is not null)
        {
            return (null, ["Пользователь с такой электронной почтой уже существует."]);
        }

        await EnsureRolesAsync();

        var user = new ApplicationUser
        {
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return (null, createResult.Errors.Select(e => e.Description));
        }

        await _userManager.AddToRoleAsync(user, TeacherRole);

        var now = DateTimeOffset.UtcNow;
        _db.TeacherProfiles.Add(new TeacherProfile
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            LastName = request.LastName.Trim(),
            FirstName = request.FirstName.Trim(),
            MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim(),
            ShortName = TeacherProfile.BuildShortName(request.LastName, request.FirstName, request.MiddleName),
            Email = request.Email.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        });

        _db.UserSettings.Add(new UserSettings
        {
            UserId = user.Id,
            Language = "ru",
            Theme = "System",
            NotificationsEnabled = true,
            ReminderMinutesBeforeClass = 15
        });

        await _db.SaveChangesAsync(cancellationToken);

        var tokens = await _tokenService.IssueTokensAsync(user, cancellationToken);
        return (tokens, Array.Empty<string>());
    }

    public async Task<(AuthResponse? Response, string? Error)> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var login = request.Login.Trim();
        var user = login.Contains('@')
            ? await _userManager.FindByEmailAsync(login)
            : await _userManager.FindByNameAsync(login);

        if (user is null)
        {
            return (null, "Неверный логин или пароль.");
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            return (null, "Учётная запись временно заблокирована из-за большого числа неудачных попыток входа.");
        }

        if (!result.Succeeded)
        {
            return (null, "Неверный логин или пароль.");
        }

        var tokens = await _tokenService.IssueTokensAsync(user, cancellationToken);
        return (tokens, null);
    }

    public Task<AuthResponse?> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
        => _tokenService.RefreshAsync(request.AccessToken, request.RefreshToken, cancellationToken);

    public async Task LogoutAsync(string userId, LogoutRequest request, CancellationToken cancellationToken = default)
        => await _tokenService.RevokeAsync(userId, request.RefreshToken, cancellationToken);

    public async Task<(bool Success, IEnumerable<string> Errors)> ChangePasswordAsync(
        string userId,
        ChangePasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return (false, ["Пользователь не найден."]);
        }

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return (false, result.Errors.Select(e => e.Description));
        }

        return (true, Array.Empty<string>());
    }

    private async Task EnsureRolesAsync()
    {
        if (!await _roleManager.RoleExistsAsync(TeacherRole))
        {
            await _roleManager.CreateAsync(new IdentityRole(TeacherRole));
        }

        if (!await _roleManager.RoleExistsAsync(AdministratorRole))
        {
            await _roleManager.CreateAsync(new IdentityRole(AdministratorRole));
        }
    }
}
