# Руководство по интеграции для команды

Документ для студентов, подключающих новые микросервисы и мобильные модули.

## 1. Как подключить новый микросервис

1. Создайте ASP.NET Core Web API проект (например `SmartUniversity.Schedule.Api`).
2. Вынесите публичные DTO в `SmartUniversity.Contracts` (или отдельный contracts-проект модуля).
3. Не копируйте внутренние EF-модели Identity.
4. Добавьте проверку JWT (см. ниже).
5. Зарегистрируйте базовый URL сервиса в мобильной конфигурации (`Core/Configuration`).

Пример адреса на этапе разработки:

```text
Schedule = http://10.0.2.2:5081   # Android-эмулятор → хост-машина
```

## 2. Проверка JWT в другом ASP.NET Core Web API

Identity подписывает токены RS256. Другому сервису нужен **только публичный ключ** (`src/SmartUniversity.Identity.Api/Keys/jwt-public.pem`).

Минимальный пример:

```csharp
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var rsa = RSA.Create();
rsa.ImportFromPem(File.ReadAllText("keys/jwt-public.pem"));
var key = new RsaSecurityKey(rsa);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "SmartUniversity.Identity",
            ValidateAudience = true,
            ValidAudience = "SmartUniversity",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();
```

В `Program.cs` после построения приложения:

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

## 3. Идентификатор авторизованного преподавателя

```csharp
using System.Security.Claims;

var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
             ?? User.FindFirstValue("sub");
```

Роль:

```csharp
var role = User.FindFirstValue(ClaimTypes.Role)
           ?? User.FindFirstValue("role");
```

## 4. Общий HttpClient в мобильном приложении

Используйте сервис из `Core/Networking` (например `IApiClient` / `AuthenticatedHttpClient`):

- базовые адреса берутся из `IServiceEndpoints`;
- Access Token добавляется в `Authorization: Bearer ...` автоматически;
- при `401` выполняется refresh + один повтор исходного запроса;
- модули не создают собственные «сырые» `HttpClient` с хардкодом URL.

Пример для условного Schedule Service:

```csharp
public sealed class ScheduleApiService
{
    private readonly IApiClient _api;

    public ScheduleApiService(IApiClient api) => _api = api;

    public Task<string> GetStubAsync(CancellationToken ct = default)
        => _api.GetStringAsync(ServiceNames.Schedule, "/api/schedule/me", ct);
}
```

## 5. Регистрация новой мобильной страницы

1. Создайте папку `Modules/Schedule/Views` и `ViewModels`.
2. Добавьте `SchedulePage.xaml` + `ScheduleViewModel`.
3. В модульном `ScheduleModule.cs` реализуйте регистрацию:

```csharp
public sealed class ScheduleModule : IAppModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddTransient<ScheduleViewModel>();
        services.AddTransient<SchedulePage>();
        services.AddTransient<ScheduleApiService>();
    }

    public void RegisterRoutes()
    {
        Routing.RegisterRoute("schedule/home", typeof(SchedulePage));
    }
}
```

4. Добавьте модуль в список регистрации в `MauiProgram.cs` одной строкой.

## 6. Dependency Injection

```csharp
builder.Services.AddTransient<MyPage>();
builder.Services.AddTransient<MyViewModel>();
builder.Services.AddSingleton<IMyService, MyService>();
```

Страницы Shell получают ViewModel через конструктор / DI.

## 7. Общие стили

Используйте ресурсы из `Resources/Styles/Colors.xaml` и `Styles.xaml`:

```xml
<Button Style="{StaticResource PrimaryButton}" Text="Сохранить" />
<Border Style="{StaticResource ModuleCard}" />
```

Не дублируйте цвета в модулях.

## 8. Передача ошибок пользователю

- Сетевой слой преобразует HTTP/транспортные ошибки в понятные сообщения.
- ViewModel показывает их через свойство `ErrorMessage` / `Snackbar`.
- Не логируйте токены и пароли.

## 9. Запуск с несколькими микросервисами

1. Поднимите Identity на `5080`.
2. Поднимите Schedule на `5081` (и т.д.).
3. В конфигурации мобильного приложения укажите:

| Среда | Identity | Другой сервис |
|---|---|---|
| Эмулятор Android | `http://10.0.2.2:5080` | `http://10.0.2.2:5081` |
| Физическое устройство | `http://<IP_ПК>:5080` | `http://<IP_ПК>:5081` |
| Windows target | `http://localhost:5080` | `http://localhost:5081` |

Модули продолжают вызывать «свои» logical service names; смена на API Gateway = правка только конфигурации базовых URL.

## Минимальный пример Schedule Service (заглушка)

Контроллер:

```csharp
[ApiController]
[Authorize]
[Route("api/schedule")]
public class ScheduleController : ControllerBase
{
    [HttpGet("me")]
    public IActionResult GetMine()
        => Ok(new { message = "Модуль находится в разработке" });
}
```

Мобильная карточка «Моё расписание» открывает страницу-заглушку до реализации настоящего API.
