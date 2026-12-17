using Microsoft.EntityFrameworkCore;
using SmartUniversity.Contracts.Settings;
using SmartUniversity.Identity.Api.Data;
using SmartUniversity.Identity.Api.Data.Entities;

namespace SmartUniversity.Identity.Api.Services;

public sealed class SettingsService
{
    private readonly ApplicationDbContext _db;

    public SettingsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<UserSettingsDto> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var settings = await _db.UserSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (settings is null)
        {
            settings = new UserSettings { UserId = userId };
            _db.UserSettings.Add(settings);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Map(settings);
    }

    public async Task<UserSettingsDto> UpdateAsync(
        string userId,
        UserSettingsDto request,
        CancellationToken cancellationToken = default)
    {
        var settings = await _db.UserSettings.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (settings is null)
        {
            settings = new UserSettings { UserId = userId };
            _db.UserSettings.Add(settings);
        }

        settings.Language = request.Language;
        settings.Theme = request.Theme;
        settings.NotificationsEnabled = request.NotificationsEnabled;
        settings.ReminderMinutesBeforeClass = request.ReminderMinutesBeforeClass;

        await _db.SaveChangesAsync(cancellationToken);
        return Map(settings);
    }

    private static UserSettingsDto Map(UserSettings settings) => new()
    {
        UserId = settings.UserId,
        Language = settings.Language,
        Theme = settings.Theme,
        NotificationsEnabled = settings.NotificationsEnabled,
        ReminderMinutesBeforeClass = settings.ReminderMinutesBeforeClass
    };
}
