using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using SmartUniversity.Identity.Api.Options;

namespace SmartUniversity.Identity.Api.Infrastructure;

public static class JwtKeyProvider
{
    public static RsaSecurityKey CreateSigningKey(JwtOptions options, IHostEnvironment environment)
    {
        var privatePath = ResolvePath(options.PrivateKeyPath, environment);
        var publicPath = ResolvePath(options.PublicKeyPath, environment);

        Directory.CreateDirectory(Path.GetDirectoryName(privatePath)!);

        if (!File.Exists(privatePath) || !File.Exists(publicPath))
        {
            using var rsa = RSA.Create(2048);
            File.WriteAllText(privatePath, rsa.ExportRSAPrivateKeyPem());
            File.WriteAllText(publicPath, rsa.ExportRSAPublicKeyPem());
        }

        var privatePem = File.ReadAllText(privatePath);
        var key = RSA.Create();
        key.ImportFromPem(privatePem);
        return new RsaSecurityKey(key) { KeyId = "smart-university-identity" };
    }

    public static RsaSecurityKey CreateValidationKey(JwtOptions options, IHostEnvironment environment)
    {
        var publicPath = ResolvePath(options.PublicKeyPath, environment);
        var publicPem = File.ReadAllText(publicPath);
        var key = RSA.Create();
        key.ImportFromPem(publicPem);
        return new RsaSecurityKey(key) { KeyId = "smart-university-identity" };
    }

    private static string ResolvePath(string path, IHostEnvironment environment)
        => Path.IsPathRooted(path) ? path : Path.Combine(environment.ContentRootPath, path);
}
