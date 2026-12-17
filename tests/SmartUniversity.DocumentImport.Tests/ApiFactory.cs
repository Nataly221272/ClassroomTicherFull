using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using SmartUniversity.DocumentImport.Api.Data;
using SmartUniversity.DocumentImport.Api.Services.Integration;
using SmartUniversity.DocumentImport.Api.Services.ScheduleParsers;
using System.IdentityModel.Tokens.Jwt;

namespace SmartUniversity.DocumentImport.Tests;

public sealed class DocumentImportFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = "DocumentImportTests_" + Guid.NewGuid().ToString("N");
    public string StoragePath { get; } = Path.Combine(Path.GetTempPath(), "su-import-" + Guid.NewGuid().ToString("N"));
    public FakeSchedule Schedule { get; } = new();
    public FakeProfiles Profiles { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("DocumentImport:EnableWorker", "false");
        builder.UseSetting("DocumentImport:StoragePath", StoragePath);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<DocumentImportDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<DocumentImportDbContext>>();
            services.RemoveAll<DocumentImportDbContext>();
            services.AddDbContext<DocumentImportDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.RemoveAll<ITeacherProfileSource>();
            services.RemoveAll<IScheduleGateway>();
            services.AddSingleton<ITeacherProfileSource>(Profiles);
            services.AddSingleton<IScheduleGateway>(Schedule);
            services.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (Directory.Exists(StoragePath))
        {
            try
            {
                Directory.Delete(StoragePath, recursive: true);
            }
            catch
            {
                // файл ещё может быть открыт
            }
        }
    }
}

public sealed class FakeProfiles : ITeacherProfileSource
{
    public TeacherProfile Profile { get; set; } = new()
    {
        UserId = "teacher",
        LastName = "Надькин",
        FirstName = "Леонид",
        MiddleName = "Юрьевич"
    };

    public Task<TeacherProfile> GetAsync(string bearer, CancellationToken cancellationToken) => Task.FromResult(Profile);
}

public sealed class FakeSchedule : IScheduleGateway
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public bool Unavailable { get; set; }
    public List<string> Keys { get; } = [];
    public List<string> Payloads { get; } = [];

    public Task<ScheduleContext> LoadContextAsync(string bearer, CancellationToken cancellationToken)
    {
        if (Unavailable)
        {
            return Task.FromResult(new ScheduleContext { Warning = "Schedule Service недоступен. Время пар и учебная неделя не загружены." });
        }

        return Task.FromResult(new ScheduleContext
        {
            AcademicWeekStart = new DateOnly(2026, 12, 7),
            Bells =
            [
                new BellPair { PairNumber = 1, StartsAt = new TimeOnly(8, 0), EndsAt = new TimeOnly(9, 30) },
                new BellPair { PairNumber = 2, StartsAt = new TimeOnly(9, 40), EndsAt = new TimeOnly(11, 10) }
            ]
        });
    }

    public Task<ScheduleSendResult> SendAsync(string bearer, object request, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(request, Json);
        Payloads.Add(json);
        if (Unavailable)
        {
            return Task.FromResult(new ScheduleSendResult
            {
                Delivered = false,
                StatusCode = 0,
                Error = "Schedule Service недоступен. Подтверждённый результат сохранён, отправку можно повторить."
            });
        }

        using var document = JsonDocument.Parse(json);
        var key = document.RootElement.GetProperty("idempotencyKey").GetString() ?? string.Empty;
        var count = document.RootElement.GetProperty("lessons").GetArrayLength();
        var replay = Keys.Contains(key);
        if (!replay)
        {
            Keys.Add(key);
        }

        var body = new ScheduleImportResponse
        {
            BatchId = document.RootElement.GetProperty("batchId").GetGuid(),
            ItemsTotal = count,
            Created = replay ? 0 : count,
            Updated = 0,
            Skipped = replay ? count : 0,
            ItemsImported = replay ? 0 : count
        };
        return Task.FromResult(new ScheduleSendResult
        {
            Delivered = true,
            StatusCode = replay ? 200 : 201,
            Body = body,
            ResponseJson = JsonSerializer.Serialize(body, Json)
        });
    }
}

internal static class TestTokens
{
    private static readonly object Gate = new();
    private static RSA? _key;

    public static HttpClient Client(DocumentImportFactory factory, string? userId)
    {
        var client = factory.CreateClient();
        if (userId is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Create(userId));
        }

        return client;
    }

    public static string Create(string userId)
    {
        lock (Gate)
        {
            _key ??= LoadKey();
            var credentials = new SigningCredentials(new RsaSecurityKey(_key) { KeyId = "smart-university-identity" }, SecurityAlgorithms.RsaSha256);
            var token = new JwtSecurityToken(
                issuer: "SmartUniversity.Identity",
                audience: "SmartUniversity",
                claims:
                [
                    new Claim(JwtRegisteredClaimNames.Sub, userId),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                    new Claim(ClaimTypes.NameIdentifier, userId),
                    new Claim(ClaimTypes.Role, "Teacher")
                ],
                notBefore: DateTime.UtcNow.AddMinutes(-1),
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    private static RSA LoadKey()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "SmartUniversity.Identity.Api", "Keys", "jwt-private.pem");
            if (File.Exists(candidate))
            {
                var rsa = RSA.Create();
                rsa.ImportFromPem(File.ReadAllText(candidate));
                return rsa;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Не найден приватный ключ Identity для подписи тестовых токенов.");
    }
}
