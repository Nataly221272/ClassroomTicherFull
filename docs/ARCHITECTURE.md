# Архитектура Smart University

## Назначение

Мобильная информационная система «Smart University — личный кабинет преподавателя» строится по микросервисной архитектуре. В текущем этапе реализованы:

- **Identity Service** (`SmartUniversity.Identity.Api`) — регистрация, авторизация, профиль и настройки.
- **Мобильный клиент** (`SmartUniversity.Mobile`) — единое .NET MAUI-приложение с модульной структурой.
- **Общие контракты** (`SmartUniversity.Contracts`) — DTO для обмена между клиентом и Identity Service.

Остальные сервисы (Schedule, DocumentImport, Elibrary, Science) подключаются позже без переделки каркаса.

## Компоненты решения

```
SmartUniversity.sln
├── src/SmartUniversity.Contracts      # общие DTO
├── src/SmartUniversity.Identity.Api  # ASP.NET Core Web API + EF Core + Identity + JWT
├── src/SmartUniversity.Mobile       # .NET MAUI (Android first)
└── tests/SmartUniversity.Identity.Tests
```

Серверная и мобильная части запускаются независимо.

## Identity Service

- ASP.NET Core Identity хранит пользователей, роли и пароли (хеширование штатное).
- Дополнительные сущности: `TeacherProfile`, `UserSettings`, `RefreshToken`.
- JWT Access Token подписывается асимметричным ключом RSA; Refresh Token хранится в БД в виде SHA-256 хеша.
- Другие микросервисы могут проверять Access Token по открытому ключу (`Keys/jwt-public.pem`) без обращения к БД Identity.
- Фотографии сохраняются локально в `wwwroot/uploads/photos`.

## Мобильное приложение

Структура рассчитана на подключение модулей разными студентами:

- `Core/` — аутентификация, HttpClient, навигация, конфигурация адресов сервисов.
- `Modules/<Name>/` — Views, ViewModels, Services конкретного домена.
- Регистрация маршрутов и DI через механизм модулей (минимальные правки `MauiProgram` / `AppShell`).

## Взаимодействие

На этапе разработки клиент обращается к каждому микросервису напрямую по настраиваемому базовому URL. Модули не знают про gateway; позже достаточно сменить адреса в конфигурации.

## Безопасность

- Пароли не хранятся на устройстве.
- Токены — в `SecureStorage`.
- JWT проверяет issuer, audience, подпись и срок действия.
- Lockout после неудачных попыток входа.
- Ограничение размера и типа загружаемых фотографий.
