using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartUniversity.DocumentImport.Api.Services.ScheduleParsers;

namespace SmartUniversity.DocumentImport.Api.Services.Integration;

public sealed class TeacherProfile
{
    public string UserId { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
}

public interface ITeacherProfileSource
{
    Task<TeacherProfile> GetAsync(string bearer, CancellationToken cancellationToken);
}

public sealed class ScheduleContext
{
    public DateOnly? AcademicWeekStart { get; init; }
    public IReadOnlyList<BellPair> Bells { get; init; } = [];
    public string? Warning { get; init; }
}

public sealed class ScheduleImportResponse
{
    public Guid BatchId { get; set; }
    public int ItemsTotal { get; set; }
    public int ItemsImported { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int Ambiguous { get; set; }
    public int Errors { get; set; }
}

public sealed class ScheduleSendResult
{
    public bool Delivered { get; init; }
    public int StatusCode { get; init; }
    public string? Error { get; init; }
    public ScheduleImportResponse? Body { get; init; }
    public string? ResponseJson { get; init; }
}

public interface IScheduleGateway
{
    Task<ScheduleContext> LoadContextAsync(string bearer, CancellationToken cancellationToken);
    Task<ScheduleSendResult> SendAsync(string bearer, object request, CancellationToken cancellationToken);
}

public sealed class HttpTeacherProfileSource(HttpClient client) : ITeacherProfileSource
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<TeacherProfile> GetAsync(string bearer, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/profile");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ScheduleUnavailableException("Identity Service недоступен. Профиль преподавателя не прочитан.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new ScheduleUnavailableException("Identity Service не отдал профиль. Код " + (int)response.StatusCode + ".");
        }

        var profile = await response.Content.ReadFromJsonAsync<ProfileBody>(Json, cancellationToken)
            ?? throw new ScheduleUnavailableException("Identity Service вернул пустой профиль.");
        if (string.IsNullOrWhiteSpace(profile.LastName) || string.IsNullOrWhiteSpace(profile.FirstName))
        {
            throw new ScheduleUnavailableException("В профиле Identity не заполнены фамилия и имя.");
        }

        return new TeacherProfile
        {
            UserId = profile.UserId ?? string.Empty,
            LastName = profile.LastName,
            FirstName = profile.FirstName,
            MiddleName = profile.MiddleName
        };
    }

    private sealed class ProfileBody
    {
        public string? UserId { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
    }
}

public sealed class HttpScheduleGateway(HttpClient client) : IScheduleGateway
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ScheduleContext> LoadContextAsync(string bearer, CancellationToken cancellationToken)
    {
        try
        {
            var settings = await GetAsync<SettingsBody>(bearer, "api/schedule/settings", cancellationToken);
            var bells = await GetAsync<List<BellBody>>(bearer, "api/bell-schedule", cancellationToken) ?? [];
            return new ScheduleContext
            {
                AcademicWeekStart = settings?.AcademicWeekStart,
                Bells = bells.Select(x => new BellPair { PairNumber = x.PairNumber, StartsAt = x.StartsAt, EndsAt = x.EndsAt }).ToList()
            };
        }
        catch (ScheduleUnavailableException ex)
        {
            return new ScheduleContext { Warning = ex.Message };
        }
    }

    public async Task<ScheduleSendResult> SendAsync(string bearer, object request, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/schedule/import")
        {
            Content = JsonContent.Create(request, options: Json)
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(message, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new ScheduleSendResult
            {
                Delivered = false,
                StatusCode = 0,
                Error = "Schedule Service недоступен. Подтверждённый результат сохранён, отправку можно повторить."
            };
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return new ScheduleSendResult
            {
                Delivered = false,
                StatusCode = (int)response.StatusCode,
                Error = string.IsNullOrWhiteSpace(body) ? "Schedule Service вернул код " + (int)response.StatusCode + "." : Trim(body),
                ResponseJson = body
            };
        }

        var parsed = JsonSerializer.Deserialize<ScheduleImportResponse>(body, Json);
        return new ScheduleSendResult
        {
            Delivered = true,
            StatusCode = (int)response.StatusCode,
            Body = parsed,
            ResponseJson = body
        };
    }

    private async Task<T?> GetAsync<T>(string bearer, string url, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, url);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(message, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ScheduleUnavailableException("Schedule Service недоступен. Время пар и учебная неделя не загружены.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new ScheduleUnavailableException("Schedule Service не отдал " + url + ". Код " + (int)response.StatusCode + ".");
        }

        return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
    }

    private static string Trim(string value) => value.Length <= 500 ? value : value[..500];

    private sealed class SettingsBody
    {
        public DateOnly? AcademicWeekStart { get; set; }
    }

    private sealed class BellBody
    {
        public short PairNumber { get; set; }
        public TimeOnly StartsAt { get; set; }
        public TimeOnly EndsAt { get; set; }
    }
}

public sealed class ScheduleUnavailableException(string message) : Exception(message);
