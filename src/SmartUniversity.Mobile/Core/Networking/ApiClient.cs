using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartUniversity.Contracts.Auth;
using SmartUniversity.Mobile.Core.Authentication;
using SmartUniversity.Mobile.Core.Configuration;

namespace SmartUniversity.Mobile.Core.Networking;

public sealed class ApiClient : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IServiceEndpoints _endpoints;
    private readonly AuthSession _session;
    private readonly ITokenStore _tokenStore;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public ApiClient(
        IHttpClientFactory httpClientFactory,
        IServiceEndpoints endpoints,
        AuthSession session,
        ITokenStore tokenStore)
    {
        _httpClientFactory = httpClientFactory;
        _endpoints = endpoints;
        _session = session;
        _tokenStore = tokenStore;
    }

    public Task<T?> GetAsync<T>(string serviceName, string relativeUrl, CancellationToken cancellationToken = default)
        => SendAsync<T>(HttpMethod.Get, serviceName, relativeUrl, null, cancellationToken);

    public Task<TResponse?> PostAsync<TRequest, TResponse>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default)
        => SendAsync<TResponse>(HttpMethod.Post, serviceName, relativeUrl, body, cancellationToken);

    public async Task PostAsync<TRequest>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default)
        => await SendAsync<object>(HttpMethod.Post, serviceName, relativeUrl, body, cancellationToken);

    public Task<TResponse?> PutAsync<TRequest, TResponse>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default)
        => SendAsync<TResponse>(HttpMethod.Put, serviceName, relativeUrl, body, cancellationToken);

    public async Task DeleteAsync(string serviceName, string relativeUrl, CancellationToken cancellationToken = default)
        => await SendAsync<object>(HttpMethod.Delete, serviceName, relativeUrl, null, cancellationToken);

    public async Task<TResponse?> PostMultipartAsync<TResponse>(string serviceName, string relativeUrl, MultipartFormDataContent content, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(serviceName, relativeUrl)) { Content = content };
        return await SendRequestAsync<TResponse>(request, allowRefresh: true, cancellationToken);
    }

    public Task<byte[]> PostForBytesAsync<TRequest>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(serviceName, relativeUrl))
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };
        return SendBytesAsync(request, allowRefresh: true, cancellationToken);
    }

    private Task<T?> SendAsync<T>(HttpMethod method, string serviceName, string relativeUrl, object? body, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(method, BuildUri(serviceName, relativeUrl));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }

        return SendRequestAsync<T>(request, allowRefresh: true, cancellationToken);
    }

    private async Task<T?> SendRequestAsync<T>(HttpRequestMessage request, bool allowRefresh, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("SmartUniversity");
        AttachBearer(request);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiException("Превышено время ожидания ответа сервера.", inner: ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException("Сервер недоступен. Проверьте подключение и адрес API.", inner: ex);
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized && allowRefresh)
        {
            var refreshed = await TryRefreshAsync(cancellationToken);
            if (refreshed)
            {
                using var retry = await CloneRequestAsync(request);
                AttachBearer(retry);
                return await SendRequestAsync<T>(retry, allowRefresh: false, cancellationToken);
            }

            throw new ApiException("Сессия истекла. Войдите снова.", 401);
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new ApiException("Недостаточно прав для выполнения операции.", 403);
        }

        if (response.StatusCode == HttpStatusCode.NoContent || response.StatusCode == HttpStatusCode.Created && typeof(T) == typeof(object))
        {
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NoContent)
            {
                await ThrowProblemAsync(response);
            }

            return default;
        }

        if (!response.IsSuccessStatusCode)
        {
            await ThrowProblemAsync(response);
        }

        if (typeof(T) == typeof(object) || response.Content.Headers.ContentLength == 0)
        {
            return default;
        }

        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
    }

    private async Task<byte[]> SendBytesAsync(HttpRequestMessage request, bool allowRefresh, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("SmartUniversity");
        AttachBearer(request);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiException("Превышено время ожидания ответа сервера.", inner: ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException("Сервер недоступен. Проверьте подключение и адрес API.", inner: ex);
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized && allowRefresh)
        {
            var refreshed = await TryRefreshAsync(cancellationToken);
            if (refreshed)
            {
                using var retry = await CloneRequestAsync(request);
                AttachBearer(retry);
                return await SendBytesAsync(retry, allowRefresh: false, cancellationToken);
            }

            throw new ApiException("Сессия истекла. Войдите снова.", 401);
        }

        if (!response.IsSuccessStatusCode)
        {
            await ThrowProblemAsync(response);
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (bytes.Length == 0)
        {
            throw new ApiException("Сервер вернул пустой файл.");
        }

        return bytes;
    }

    private async Task<bool> TryRefreshAsync(CancellationToken cancellationToken)
    {
        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (string.IsNullOrWhiteSpace(_session.AccessToken) || string.IsNullOrWhiteSpace(_session.RefreshToken))
            {
                return false;
            }

            var client = _httpClientFactory.CreateClient("SmartUniversity");
            using var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(ServiceNames.Identity, "api/auth/refresh"))
            {
                Content = JsonContent.Create(new RefreshTokenRequest
                {
                    AccessToken = _session.AccessToken,
                    RefreshToken = _session.RefreshToken
                }, options: JsonOptions)
            };

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, cancellationToken);
            }
            catch
            {
                return false;
            }

            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions, cancellationToken);
            if (auth is null || string.IsNullOrWhiteSpace(auth.AccessToken))
            {
                return false;
            }

            _session.UpdateTokens(auth.AccessToken, auth.RefreshToken);
            await _tokenStore.SaveAsync(auth.AccessToken, auth.RefreshToken, cancellationToken);
            return true;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private void AttachBearer(HttpRequestMessage request)
    {
        if (!string.IsNullOrWhiteSpace(_session.AccessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
        }
    }

    private Uri BuildUri(string serviceName, string relativeUrl)
        => new(_endpoints.GetBaseAddress(serviceName), relativeUrl.TrimStart('/'));

    private static async Task ThrowProblemAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        string message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Некорректные данные запроса.",
            HttpStatusCode.Conflict => "Конфликт данных.",
            HttpStatusCode.NotFound => "Ресурс не найден.",
            HttpStatusCode.Locked => "Учётная запись временно заблокирована.",
            _ => $"Ошибка сервера ({(int)response.StatusCode})."
        };

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                message = detail.GetString() ?? message;
            }
        }
        catch
        {
            // ignore parse errors
        }

        throw new ApiException(message, (int)response.StatusCode, body);
    }

    private static async Task<HttpRequestMessage> CloneRequestAsync(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);
        if (request.Content is not null)
        {
            var bytes = await request.Content.ReadAsByteArrayAsync();
            clone.Content = new ByteArrayContent(bytes);
            foreach (var header in request.Content.Headers)
            {
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        foreach (var header in request.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return clone;
    }
}
