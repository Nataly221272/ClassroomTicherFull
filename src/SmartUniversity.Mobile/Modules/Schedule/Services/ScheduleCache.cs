using System.Text.Json;
using SQLite;
using SmartUniversity.Mobile.Modules.Schedule.Models;

namespace SmartUniversity.Mobile.Modules.Schedule.Services;

public sealed class ScheduleCache
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _databasePath;
    private SQLiteAsyncConnection? _connection;

    public ScheduleCache()
        : this(Path.Combine(FileSystem.AppDataDirectory, "schedule-cache.db"))
    {
    }

    public ScheduleCache(string databasePath)
    {
        _databasePath = databasePath;
    }

    public async Task<IReadOnlyList<LessonModel>> ReadRangeAsync(string userId, DateOnly from, DateOnly to)
    {
        var rows = await RowsAsync(userId);
        var fromKey = Key(from);
        var toKey = Key(to);
        return rows
            .Where(row => string.CompareOrdinal(row.LessonDate, fromKey) >= 0 && string.CompareOrdinal(row.LessonDate, toKey) <= 0)
            .Select(Read)
            .Where(lesson => lesson is not null)
            .Select(lesson => lesson!)
            .ToList();
    }

    public async Task<IReadOnlyList<LessonModel>> ReadAllAsync(string userId)
    {
        var rows = await RowsAsync(userId);
        return rows.Select(Read).Where(lesson => lesson is not null).Select(lesson => lesson!).ToList();
    }

    public async Task<IReadOnlyList<Guid>> ReplaceRangeAsync(string userId, DateOnly from, DateOnly to, IReadOnlyList<LessonModel> lessons)
    {
        var connection = await ConnectionAsync();
        var rows = await connection.Table<CachedLessonRow>().Where(row => row.UserId == userId).ToListAsync();
        var fromKey = Key(from);
        var toKey = Key(to);
        var inRange = rows
            .Where(row => string.CompareOrdinal(row.LessonDate, fromKey) >= 0 && string.CompareOrdinal(row.LessonDate, toKey) <= 0)
            .ToList();
        var kept = lessons.Select(lesson => lesson.Id).ToHashSet();
        var removed = new List<Guid>();
        foreach (var row in inRange)
        {
            if (Guid.TryParse(row.LessonId, out var id) && !kept.Contains(id))
            {
                removed.Add(id);
            }

            await connection.DeleteAsync(row);
        }

        foreach (var lesson in lessons)
        {
            await connection.InsertOrReplaceAsync(Write(userId, lesson));
        }

        return removed;
    }

    public async Task UpsertAsync(string userId, LessonModel lesson)
    {
        var connection = await ConnectionAsync();
        await connection.InsertOrReplaceAsync(Write(userId, lesson));
    }

    public async Task RemoveAsync(string userId, Guid lessonId)
    {
        var connection = await ConnectionAsync();
        await connection.DeleteAsync<CachedLessonRow>(RowKey(userId, lessonId));
    }

    public async Task<DateTimeOffset?> GetSyncedAtAsync(string userId)
    {
        var connection = await ConnectionAsync();
        var row = await connection.FindAsync<ScheduleSyncRow>(userId);
        return row is not null && DateTimeOffset.TryParse(row.SyncedAt, out var at) ? at : null;
    }

    public async Task SetSyncedAtAsync(string userId, DateTimeOffset syncedAt)
    {
        var connection = await ConnectionAsync();
        await connection.InsertOrReplaceAsync(new ScheduleSyncRow
        {
            UserId = userId,
            SyncedAt = syncedAt.ToString("O")
        });
    }

    public async Task<ReminderPreference?> GetPreferenceAsync(string userId)
    {
        var connection = await ConnectionAsync();
        var row = await connection.FindAsync<ReminderPreferenceRow>(userId);
        return row is null ? null : new ReminderPreference(Normalize(row.Minutes), row.NotificationsEnabled);
    }

    public async Task SavePreferenceAsync(string userId, ReminderPreference preference)
    {
        var connection = await ConnectionAsync();
        await connection.InsertOrReplaceAsync(new ReminderPreferenceRow
        {
            UserId = userId,
            Minutes = Normalize(preference.Minutes),
            NotificationsEnabled = preference.Enabled
        });
    }

    public static int Normalize(int minutes) => minutes is 5 or 10 or 15 or 30 or 60 ? minutes : 15;

    private async Task<List<CachedLessonRow>> RowsAsync(string userId)
    {
        var connection = await ConnectionAsync();
        return await connection.Table<CachedLessonRow>().Where(row => row.UserId == userId).ToListAsync();
    }

    private async Task<SQLiteAsyncConnection> ConnectionAsync()
    {
        if (_connection is not null)
        {
            return _connection;
        }

        await _gate.WaitAsync();
        try
        {
            if (_connection is null)
            {
                SQLitePCL.Batteries_V2.Init();
                var connection = new SQLiteAsyncConnection(_databasePath);
                await connection.CreateTableAsync<CachedLessonRow>();
                await connection.CreateTableAsync<ScheduleSyncRow>();
                await connection.CreateTableAsync<ReminderPreferenceRow>();
                _connection = connection;
            }

            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static CachedLessonRow Write(string userId, LessonModel lesson)
    {
        return new CachedLessonRow
        {
            Key = RowKey(userId, lesson.Id),
            UserId = userId,
            LessonId = lesson.Id.ToString("D"),
            LessonDate = Key(lesson.LessonDate),
            Payload = JsonSerializer.Serialize(lesson, JsonOptions)
        };
    }

    private static LessonModel? Read(CachedLessonRow row)
    {
        try
        {
            return JsonSerializer.Deserialize<LessonModel>(row.Payload, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string RowKey(string userId, Guid lessonId) => userId + "|" + lessonId.ToString("D");

    private static string Key(DateOnly date) => date.ToString("yyyy-MM-dd");
}

public readonly record struct ReminderPreference(int Minutes, bool Enabled);

public sealed class CachedLessonRow
{
    [PrimaryKey]
    public string Key { get; set; } = string.Empty;

    [Indexed]
    public string UserId { get; set; } = string.Empty;

    public string LessonId { get; set; } = string.Empty;

    [Indexed]
    public string LessonDate { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;
}

public sealed class ScheduleSyncRow
{
    [PrimaryKey]
    public string UserId { get; set; } = string.Empty;

    public string SyncedAt { get; set; } = string.Empty;
}

public sealed class ReminderPreferenceRow
{
    [PrimaryKey]
    public string UserId { get; set; } = string.Empty;

    public int Minutes { get; set; } = 15;

    public bool NotificationsEnabled { get; set; } = true;
}
