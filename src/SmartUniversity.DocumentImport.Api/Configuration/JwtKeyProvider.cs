using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace SmartUniversity.DocumentImport.Api.Configuration;

public static class JwtKeyProvider
{
    public static RsaSecurityKey CreateValidationKey(JwtOptions options, IHostEnvironment environment)
    {
        var publicPath = Path.IsPathRooted(options.PublicKeyPath)
            ? options.PublicKeyPath
            : Path.Combine(environment.ContentRootPath, options.PublicKeyPath);
        if (!File.Exists(publicPath))
        {
            throw new InvalidOperationException(
                $"Публичный ключ JWT не найден: {publicPath}. Скопируйте jwt-public.pem из Identity Service. Новая пара ключей не создаётся.");
        }

        var key = RSA.Create();
        key.ImportFromPem(File.ReadAllText(publicPath));
        return new RsaSecurityKey(key) { KeyId = "smart-university-identity" };
    }
}
