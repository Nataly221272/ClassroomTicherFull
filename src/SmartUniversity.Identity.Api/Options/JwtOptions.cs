namespace SmartUniversity.Identity.Api.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "SmartUniversity.Identity";
    public string Audience { get; set; } = "SmartUniversity";
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 14;
    public string PrivateKeyPath { get; set; } = "Keys/jwt-private.pem";
    public string PublicKeyPath { get; set; } = "Keys/jwt-public.pem";
}
