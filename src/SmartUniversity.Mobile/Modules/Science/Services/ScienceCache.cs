using System.Text.Json;
using SQLite;
using SmartUniversity.Mobile.Modules.Science.Models;

namespace SmartUniversity.Mobile.Modules.Science.Services;

public sealed class ScienceCache
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _databasePath;
    private SQLiteAsyncConnection? _connection;

    public ScienceCache()
        : this(Path.Combine(FileSystem.AppDataDirectory, "science-cache.db"))
    {
    }

    public ScienceCache(string databasePath) => _databasePath = databasePath;

    public async Task SaveSummaryAsync(string userId, ScienceStatistics statistics)
        => await SaveAsync(new ScienceBlob { UserId = userId, Payload = JsonSerializer.Serialize(statistics, JsonOptions), SavedAt = DateTimeOffset.Now.ToString("O") }, "summary");

    public async Task<ScienceStatistics?> ReadSummaryAsync(string userId)
        => await ReadAsync<ScienceStatistics>(userId, "summary");

    public async Task SaveListAsync(string userId, IReadOnlyList<ScienceWork> items)
        => await SaveAsync(new ScienceBlob { UserId = userId, Payload = JsonSerializer.Serialize(items, JsonOptions), SavedAt = DateTimeOffset.Now.ToString("O") }, "list");

    public async Task<IReadOnlyList<ScienceWork>?> ReadListAsync(string userId)
        => await ReadAsync<List<ScienceWork>>(userId, "list");

    public async Task SaveDetailsAsync(string userId, ScienceWorkDetails details)
    {
        var connection = await ConnectionAsync();
        await connection.InsertOrReplaceAsync(new ScienceDetailRow
        {
            Key = userId + "|" + details.Id.ToString("D"),
            UserId = userId,
            Payload = JsonSerializer.Serialize(details, JsonOptions)
        });
    }

    public async Task<ScienceWorkDetails?> ReadDetailsAsync(string userId, Guid id)
    {
        var connection = await ConnectionAsync();
        var row = await connection.FindAsync<ScienceDetailRow>(userId + "|" + id.ToString("D"));
        if (row is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ScienceWorkDetails>(row.Payload, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task SaveAsync(ScienceBlob blob, string kind)
    {
        var connection = await ConnectionAsync();
        blob.Kind = kind;
        blob.UserId = kind + "|" + blob.UserId;
        await connection.InsertOrReplaceAsync(blob);
    }

    private async Task<T?> ReadAsync<T>(string userId, string kind)
    {
        var connection = await ConnectionAsync();
        var row = await connection.FindAsync<ScienceBlob>(kind + "|" + userId);
        if (row is null)
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(row.Payload, JsonOptions);
        }
        catch (JsonException)
        {
            return default;
        }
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
                await connection.CreateTableAsync<ScienceBlob>();
                await connection.CreateTableAsync<ScienceDetailRow>();
                _connection = connection;
            }

            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    private sealed class ScienceBlob
    {
        [PrimaryKey]
        public string UserId { get; set; } = "";

        public string Kind { get; set; } = "";
        public string Payload { get; set; } = "";
        public string SavedAt { get; set; } = "";
    }

    private sealed class ScienceDetailRow
    {
        [PrimaryKey]
        public string Key { get; set; } = "";

        public string UserId { get; set; } = "";
        public string Payload { get; set; } = "";
    }
}
