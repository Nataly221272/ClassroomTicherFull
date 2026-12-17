namespace SmartUniversity.Mobile.Core.Authentication;

public sealed class SecureTokenStore : ITokenStore
{
    private const string AccessKey = "su.access_token";
    private const string RefreshKey = "su.refresh_token";

    public async Task SaveAsync(string accessToken, string refreshToken, CancellationToken cancellationToken = default)
    {
        await SecureStorage.Default.SetAsync(AccessKey, accessToken);
        await SecureStorage.Default.SetAsync(RefreshKey, refreshToken);
    }

    public async Task<(string? AccessToken, string? RefreshToken)> GetAsync(CancellationToken cancellationToken = default)
    {
        var access = await SecureStorage.Default.GetAsync(AccessKey);
        var refresh = await SecureStorage.Default.GetAsync(RefreshKey);
        return (access, refresh);
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        SecureStorage.Default.Remove(AccessKey);
        SecureStorage.Default.Remove(RefreshKey);
        return Task.CompletedTask;
    }
}
