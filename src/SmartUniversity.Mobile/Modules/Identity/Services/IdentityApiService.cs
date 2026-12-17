using SmartUniversity.Contracts.Auth;
using SmartUniversity.Contracts.Profile;
using SmartUniversity.Contracts.Settings;
using SmartUniversity.Mobile.Core.Authentication;
using SmartUniversity.Mobile.Core.Configuration;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Modules.Identity.Services;

public sealed class IdentityApiService
{
    private readonly IApiClient _api;
    private readonly AuthSession _session;
    private readonly ITokenStore _tokenStore;
    private readonly ILessonReminders _reminders;

    public IdentityApiService(IApiClient api, AuthSession session, ITokenStore tokenStore, ILessonReminders reminders)
    {
        _api = api;
        _session = session;
        _tokenStore = tokenStore;
        _reminders = reminders;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _api.PostAsync<RegisterRequest, AuthResponse>(ServiceNames.Identity, "api/auth/register", request, cancellationToken)
                       ?? throw new ApiException("Пустой ответ сервера при регистрации.");
        await PersistSessionAsync(response, cancellationToken);
        return response;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _api.PostAsync<LoginRequest, AuthResponse>(ServiceNames.Identity, "api/auth/login", request, cancellationToken)
                       ?? throw new ApiException("Пустой ответ сервера при входе.");
        await PersistSessionAsync(response, cancellationToken);
        return response;
    }

    public async Task<bool> TryRestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        var (access, refresh) = await _tokenStore.GetAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(access) || string.IsNullOrWhiteSpace(refresh))
        {
            return false;
        }

        _session.UpdateTokens(access, refresh);

        try
        {
            var refreshed = await _api.PostAsync<RefreshTokenRequest, AuthResponse>(
                ServiceNames.Identity,
                "api/auth/refresh",
                new RefreshTokenRequest { AccessToken = access, RefreshToken = refresh },
                cancellationToken);

            if (refreshed is null)
            {
                await LogoutLocalAsync();
                return false;
            }

            await PersistSessionAsync(refreshed, cancellationToken);
            return true;
        }
        catch
        {
            await LogoutLocalAsync();
            return false;
        }
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_session.RefreshToken))
            {
                await _api.PostAsync(ServiceNames.Identity, "api/auth/logout", new LogoutRequest
                {
                    RefreshToken = _session.RefreshToken
                }, cancellationToken);
            }
        }
        catch
        {
            // local logout still required
        }
        finally
        {
            await LogoutLocalAsync();
        }
    }

    public async Task LogoutLocalAsync()
    {
        try
        {
            await _reminders.ClearCurrentUserAsync();
        }
        catch (Exception)
        {
            // Local sign-out still has to finish.
        }

        _session.Clear();
        await _tokenStore.ClearAsync();
    }

    public Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
        => _api.PostAsync(ServiceNames.Identity, "api/auth/change-password", request, cancellationToken);

    public Task<TeacherProfileDto?> GetProfileAsync(CancellationToken cancellationToken = default)
        => _api.GetAsync<TeacherProfileDto>(ServiceNames.Identity, "api/profile", cancellationToken);

    public Task<TeacherProfileDto?> UpdateProfileAsync(UpdateTeacherProfileRequest request, CancellationToken cancellationToken = default)
        => _api.PutAsync<UpdateTeacherProfileRequest, TeacherProfileDto>(ServiceNames.Identity, "api/profile", request, cancellationToken);

    public async Task<TeacherProfileDto?> UploadPhotoAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        var streamContent = new StreamContent(stream);
        streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        content.Add(streamContent, "file", fileName);
        return await _api.PostMultipartAsync<TeacherProfileDto>(ServiceNames.Identity, "api/profile/photo", content, cancellationToken);
    }

    public Task DeletePhotoAsync(CancellationToken cancellationToken = default)
        => _api.DeleteAsync(ServiceNames.Identity, "api/profile/photo", cancellationToken);

    public Task<UserSettingsDto?> GetSettingsAsync(CancellationToken cancellationToken = default)
        => _api.GetAsync<UserSettingsDto>(ServiceNames.Identity, "api/settings", cancellationToken);

    public Task<UserSettingsDto?> SaveSettingsAsync(UserSettingsDto settings, CancellationToken cancellationToken = default)
        => _api.PutAsync<UserSettingsDto, UserSettingsDto>(ServiceNames.Identity, "api/settings", settings, cancellationToken);

    private async Task PersistSessionAsync(AuthResponse response, CancellationToken cancellationToken)
    {
        _session.Set(response.AccessToken, response.RefreshToken, response.UserName, response.Role);
        await _tokenStore.SaveAsync(response.AccessToken, response.RefreshToken, cancellationToken);
    }
}
