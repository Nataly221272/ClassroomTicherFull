using System.Text;
using System.Text.Json;
using SmartUniversity.Contracts.Settings;
using SmartUniversity.Mobile.Core.Authentication;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Tests;

public sealed class LessonReminderTests : IDisposable
{
    private readonly string _directory;
    private readonly ScheduleCache _cache;
    private readonly SettingsApi _api = new();

    public LessonReminderTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "su-schedule-reminders", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _cache = new ScheduleCache(Path.Combine(_directory, "schedule-cache.db"));
    }

    [Fact]
    public async Task Scheduler_Stores_Two_Weeks_For_The_Token_User_Only()
    {
        var userA = Guid.NewGuid().ToString("D");
        var userB = Guid.NewGuid().ToString("D");
        var remindersA = Service(userA);
        var remindersB = Service(userB);
        var lessons = TwoWeeks();

        foreach (var lesson in lessons)
        {
            await remindersA.ApplyAsync(lesson);
        }

        await remindersB.ApplyAsync(Lesson(new DateOnly(2026, 12, 21), "Scheduled"));
        var stored = await _cache.ReadAllAsync(userA);
        Assert.Equal(14, stored.Count);
        Assert.Equal(14, stored.Select(lesson => lesson.LessonDate).Distinct().Count());
        Assert.Equal(Start.AddDays(13).DayNumber - Start.DayNumber, stored.Max(lesson => lesson.LessonDate).DayNumber - stored.Min(lesson => lesson.LessonDate).DayNumber);
        Assert.Single(await _cache.ReadAllAsync(userB));
        Assert.Empty(await _cache.ReadRangeAsync(userB, Start, Start.AddDays(13)));

        var preference = await _cache.GetPreferenceAsync(userA);
        Assert.NotNull(preference);
        Assert.Equal(30, preference.Value.Minutes);
        Assert.True(preference.Value.Enabled);
        Assert.Equal(2, _api.SettingsReads);
    }

    [Fact]
    public async Task Reschedule_Cancel_And_Delete_Update_The_Stored_Lesson()
    {
        var userId = Guid.NewGuid().ToString("D");
        var reminders = Service(userId);
        var lesson = Lesson(new DateOnly(2026, 12, 18), "Scheduled");
        await reminders.ApplyAsync(lesson);

        lesson.LessonDate = new DateOnly(2026, 12, 19);
        lesson.StartsAt = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
        lesson.EndsAt = new DateTimeOffset(2026, 12, 19, 13, 30, 0, TimeSpan.Zero);
        await reminders.ApplyAsync(lesson);
        Assert.Empty(await _cache.ReadRangeAsync(userId, new DateOnly(2026, 12, 18), new DateOnly(2026, 12, 18)));
        Assert.Equal(new DateOnly(2026, 12, 19), (await _cache.ReadAllAsync(userId)).Single().LessonDate);

        lesson.Status = "Cancelled";
        await reminders.ApplyAsync(lesson);
        Assert.Equal("Cancelled", (await _cache.ReadAllAsync(userId)).Single().Status);

        await reminders.RemoveAsync(lesson.Id);
        Assert.Empty(await _cache.ReadAllAsync(userId));
    }

    [Fact]
    public async Task Preference_Uses_The_Five_Allowed_Values_And_Ignores_A_Foreign_Token()
    {
        var userId = Guid.NewGuid().ToString("D");
        var reminders = Service(userId);
        foreach (var minutes in new[] { 5, 10, 15, 30, 60 })
        {
            await reminders.ApplyPreferenceAsync(minutes, enabled: true);
            var stored = await _cache.GetPreferenceAsync(userId);
            Assert.Equal(minutes, stored!.Value.Minutes);
            Assert.True(stored.Value.Enabled);
        }

        await reminders.ApplyPreferenceAsync(45, enabled: false);
        var normalized = await _cache.GetPreferenceAsync(userId);
        Assert.Equal(15, normalized!.Value.Minutes);
        Assert.False(normalized.Value.Enabled);

        var anonymous = new LessonReminderService(_cache, new AuthSession(), _api);
        await anonymous.ApplyAsync(Lesson(new DateOnly(2026, 12, 18), "Scheduled"));
        await anonymous.ClearCurrentUserAsync();
        Assert.Empty(await _cache.ReadAllAsync(string.Empty));
        Assert.NotNull(await _cache.GetPreferenceAsync(userId));
    }

    [Fact]
    public async Task Sync_And_Clear_Run_Against_The_Cached_Lessons()
    {
        var userId = Guid.NewGuid().ToString("D");
        var session = Session(userId);
        var reminders = new LessonReminderService(_cache, session, _api);
        var lessons = TwoWeeks();
        await _cache.ReplaceRangeAsync(userId, Start, Start.AddDays(13), lessons);

        await reminders.SyncAsync(lessons.Take(13).ToList(), [lessons[^1].Id]);
        Assert.Equal(14, (await _cache.ReadAllAsync(userId)).Count);

        await reminders.ClearCurrentUserAsync();
        Assert.Equal(14, (await _cache.ReadAllAsync(userId)).Count);
        Assert.Equal(userId, AccessTokenUser.Read(session.AccessToken));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }

    private LessonReminderService Service(string userId) => new(_cache, Session(userId), _api);

    private static AuthSession Session(string userId)
    {
        var session = new AuthSession();
        session.Set(Token(userId), "refresh", userId, "Teacher");
        return session;
    }

    private static string Token(string userId)
    {
        var payload = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["sub"] = userId,
            ["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"] = "не-этот"
        });
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return "eyJhbGciOiJub25lIn0." + encoded + ".sig";
    }

    private static readonly DateOnly Start = new(2026, 12, 7);

    private static List<LessonModel> TwoWeeks()
    {
        var lessons = new List<LessonModel>();
        for (var index = 0; index < 14; index++)
        {
            lessons.Add(Lesson(Start.AddDays(index), "Scheduled"));
        }

        return lessons;
    }

    private static LessonModel Lesson(DateOnly date, string status) => new()
    {
        Id = Guid.NewGuid(),
        SubjectName = "Информатика",
        Room = "101",
        LessonDate = date,
        StartsAt = new DateTimeOffset(date.Year, date.Month, date.Day, 9, 0, 0, TimeSpan.Zero),
        EndsAt = new DateTimeOffset(date.Year, date.Month, date.Day, 10, 30, 0, TimeSpan.Zero),
        Status = status,
        Groups = [new LessonGroupModel { GroupName = "ИС-21" }, new LessonGroupModel { GroupName = "ИС-22" }]
    };

    private sealed class SettingsApi : IApiClient
    {
        public int SettingsReads { get; private set; }

        public Task<T?> GetAsync<T>(string serviceName, string relativeUrl, CancellationToken cancellationToken = default)
        {
            SettingsReads++;
            var settings = new UserSettingsDto
            {
                ReminderMinutesBeforeClass = 30,
                NotificationsEnabled = true
            };
            return Task.FromResult((T?)(object)settings);
        }

        public Task<TResponse?> PostAsync<TRequest, TResponse>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task PostAsync<TRequest>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<TResponse?> PutAsync<TRequest, TResponse>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteAsync(string serviceName, string relativeUrl, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<TResponse?> PostMultipartAsync<TResponse>(string serviceName, string relativeUrl, MultipartFormDataContent content, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<byte[]> PostForBytesAsync<TRequest>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
