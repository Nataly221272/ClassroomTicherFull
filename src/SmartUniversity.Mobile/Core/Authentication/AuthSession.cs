namespace SmartUniversity.Mobile.Core.Authentication;

public sealed class AuthSession
{
    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public string? Role { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);

    public void Set(string accessToken, string refreshToken, string userName, string role)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        UserId = AccessTokenUser.Read(accessToken);
        UserName = userName;
        Role = role;
    }

    public void UpdateTokens(string accessToken, string refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        UserId = AccessTokenUser.Read(accessToken);
    }

    public void Clear()
    {
        AccessToken = null;
        RefreshToken = null;
        UserId = null;
        UserName = null;
        Role = null;
    }
}
