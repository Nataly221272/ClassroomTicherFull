namespace SmartUniversity.Mobile.Core.Authentication;

public interface ITokenStore
{
    Task SaveAsync(string accessToken, string refreshToken, CancellationToken cancellationToken = default);
    Task<(string? AccessToken, string? RefreshToken)> GetAsync(CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
}
