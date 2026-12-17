# Smart University — личный кабинет преподавателя

Первый модуль системы: **Identity Service** и каркас единого мобильного приложения на .NET MAUI.

## Состав решения

| Проект | Назначение |
|---|---|
| `src/SmartUniversity.Contracts` | Общие DTO |
| `src/SmartUniversity.Identity.Api` | Регистрация, JWT, профиль, настройки. Порт 5080 |
| `src/SmartUniversity.Schedule.Api` | Личное расписание преподавателя. Порт 5081 |
| `src/SmartUniversity.DocumentImport.Api` | Загрузка и разбор расписания, передача подтверждённых занятий в Schedule. Порт 5082 |
| `src/SmartUniversity.Mobile` | Мобильный клиент (Android first, проверка сборки на Windows) |
| `tests/SmartUniversity.Identity.Tests` | Автотесты Identity |
| `tests/SmartUniversity.Schedule.Tests` | Автотесты Schedule на EF InMemory |
| `tests/SmartUniversity.DocumentImport.Tests` | Автотесты DocumentImport на EF InMemory |
| `tests/SmartUniversity.Mobile.Tests` | Юнит-тесты кеша SQLite и планировщика напоминаний |

Документация Identity: `docs/ARCHITECTURE.md`, `DATABASE.md`, `API.md`, `INTEGRATION.md`, `TESTING.md`.  
Документация Schedule: `docs/SCHEDULE_ARCHITECTURE.md`, `SCHEDULE_DATABASE.md`, `SCHEDULE_API.md`, `SCHEDULE_IMPORT_CONTRACT.md`, `SCHEDULE_MOBILE_INTEGRATION.md`, `SCHEDULE_TESTING.md`, `SCHEDULE_REPORT.md`.  
Документация DocumentImport: `docs/IMPORT_ARCHITECTURE.md`, `IMPORT_DATABASE.md`, `IMPORT_API.md`, `IMPORT_ALGORITHMS.md`, `IMPORT_TEMPLATES.md`, `IMPORT_INTEGRATION.md`, `IMPORT_MOBILE.md`, `IMPORT_TESTING.md`, `IMPORT_BENCHMARK.md`.

## Требования к среде

- .NET 10 SDK
- workload **maui** (`dotnet workload install maui`)
- PostgreSQL 17+
- Android SDK / эмулятор (для запуска MAUI)
- Git

## Создание базы данных

```sql
CREATE DATABASE smart_university_identity;
```

Строка подключения (User Secrets, **не в Git**):

```powershell
cd src/SmartUniversity.Identity.Api
dotnet user-secrets set "ConnectionStrings:IdentityDatabase" "Host=localhost;Port=5432;Database=smart_university_identity;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```

Миграции Identity применяются при старте API, если строка подключения открывает PostgreSQL. Вручную:

```powershell
dotnet ef database update --project src/SmartUniversity.Identity.Api
```

`UserSecretsId` Identity: `d7eaeae1-06e5-4d0b-bfe2-ac55a74c433c`.

## База Schedule

Имя в строке подключения: `smart_university_schedule`. Эта база в ходе разработки не создавалась: пароль `CHANGE_ME` из `appsettings.json` локальный PostgreSQL не принял, миграции к серверу не применялись.

Строка по умолчанию лежит в `src/SmartUniversity.Schedule.Api/appsettings.json` и содержит пароль-заглушку. Рабочий пароль задаётся секретом, не в Git:

```powershell
cd src/SmartUniversity.Schedule.Api
dotnet user-secrets set "ConnectionStrings:ScheduleDatabase" "Host=localhost;Port=5432;Database=smart_university_schedule;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```

`UserSecretsId` Schedule: `c4e8a1d2-6b37-4f90-8c15-9a2e7d5b41f6`.

Перед первым запуском Schedule базу нужно создать самому и только потом применить миграции. Пока базы нет, `dotnet run` дойдёт до `MigrateAsync` и остановится на ошибке подключения.

```sql
CREATE DATABASE smart_university_schedule;
```

```powershell
dotnet ef database update --project src/SmartUniversity.Schedule.Api
```

Исходники миграций Schedule уже есть, они не применены:

- `20261216130207_InitialCreate`
- `20261216132436_CatalogOwnersAndCompletedStatus`
- `20261216133724_SeriesParityConflictsAndHistory`
- `20261216135441_ImportExternalIdAndIdempotency`

## База DocumentImport

Имя в строке подключения: `smart_university_document_import`. Эта база не создана: `dotnet ef database update` дошёл до PostgreSQL и получил `28P01` (пароль пользователя `postgres` не принят). Миграция в коде есть и к серверу не применялась.

```powershell
cd src/SmartUniversity.DocumentImport.Api
dotnet user-secrets set "ConnectionStrings:DocumentImportDatabase" "Host=localhost;Port=5432;Database=smart_university_document_import;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```

`UserSecretsId` DocumentImport: `a7c3e1b4-2d58-4f6a-9c01-8e4b6d2a91f3`.

```sql
CREATE DATABASE smart_university_document_import;
```

```powershell
dotnet ef database update --project src/SmartUniversity.DocumentImport.Api
```

Миграция: `src/SmartUniversity.DocumentImport.Api/Migrations/20261217081459_InitialCreate.cs`.

## Запуск Identity API

```powershell
dotnet run --project src/SmartUniversity.Identity.Api --launch-profile http
```

- API: http://localhost:5080  
- Swagger: http://localhost:5080/swagger  
- Health: http://localhost:5080/health  

Профиль `http` слушает `0.0.0.0:5080`, чтобы принимать запросы с эмулятора и устройств в LAN.

## Запуск Schedule API

Нужен публичный ключ `src/SmartUniversity.Schedule.Api/Keys/jwt-public.pem` (копия ключа Identity, `KeyId` `smart-university-identity`). Приватный ключ Schedule не хранит. Файлы `Keys/*.pem` в Git не входят.

```powershell
dotnet run --project src/SmartUniversity.Schedule.Api --launch-profile http
```

- API: http://localhost:5081
- Swagger: http://localhost:5081/swagger
- Health: http://localhost:5081/health

Профиль `http` слушает `0.0.0.0:5081`. Профиль `https` добавляет `https://0.0.0.0:7081`. При старте API вызывает `MigrateAsync`. Если базы нет или пароль не подходит, процесс останавливается на ошибке подключения.

Автотесты Schedule PostgreSQL не используют: фабрика подменяет контекст на EF InMemory.

## Запуск DocumentImport API

Нужен публичный ключ `src/SmartUniversity.DocumentImport.Api/Keys/jwt-public.pem` (копия ключа Identity). Приватный ключ сервис не хранит.

Сервис принимает только DOCX и XLSX. PDF, фотографии, сканы и DOC в загрузку не входят. Tesseract и LibreOffice для этого пути не нужны.

```powershell
dotnet run --project src/SmartUniversity.DocumentImport.Api --launch-profile http
```

- API: http://localhost:5082
- Swagger: http://localhost:5082/swagger
- Health: http://localhost:5082/health

Профиль `http` слушает `0.0.0.0:5082`. Профиль `https` добавляет `https://0.0.0.0:7082`. При старте API вызывает `MigrateAsync`. Если базы нет или пароль не подходит, процесс останавливается на ошибке подключения.

Автотесты DocumentImport PostgreSQL не используют.

## Адреса: localhost, LAN и эмулятор

| Где запускается клиент | Identity | Schedule | DocumentImport |
|---|---|---|---|
| Браузер / Windows на том же ПК | `http://localhost:5080` | `http://localhost:5081` | `http://localhost:5082` |
| Android Emulator | `http://10.0.2.2:5080` | `http://10.0.2.2:5081` | `http://10.0.2.2:5082` |
| Физический Android в Wi‑Fi | `http://<IP_ПК>:5080` | `http://<IP_ПК>:5081` | `http://<IP_ПК>:5082` |

`localhost` внутри эмулятора — это сам эмулятор, а не ваш компьютер. Поэтому для эмулятора нужен `10.0.2.2`.

## Запуск мобильного приложения

Нужен **Android SDK** (через Android Studio). Без него сборка `net10.0-android` завершится ошибкой `XA5300`.

Проверка компиляции без Android SDK (Windows TFM):

```powershell
dotnet build src/SmartUniversity.Mobile/SmartUniversity.Mobile.csproj -f net10.0-windows10.0.19041.0
```

Сборка и запуск на Android:

```powershell
dotnet build src/SmartUniversity.Mobile/SmartUniversity.Mobile.csproj -f net10.0-android
dotnet build src/SmartUniversity.Mobile/SmartUniversity.Mobile.csproj -t:Run -f net10.0-android
```

В `ServiceEndpoints` для Android заданы Identity `http://10.0.2.2:5080`, Schedule `http://10.0.2.2:5081` и DocumentImport `http://10.0.2.2:5082`. На Windows те же порты на `localhost`. Elibrary указывает на адрес Identity и отдельного API не имеет.

### Физическое устройство

1. Включите режим разработчика и USB debugging.
2. Узнайте IP ПК в локальной сети (`ipconfig`).
3. Убедитесь, что firewall разрешает входящие на порты 5080, 5081 и 5082.
4. Для физического устройства адреса в `ServiceEndpoints` нужно сменить с `10.0.2.2` на `http://<IP_ПК>:5080`, `:5081` и `:5082`. В текущем коде IP устройства не прописан.
5. Разверните приложение на устройство.

## Тесты

```powershell
dotnet test tests/SmartUniversity.Identity.Tests
dotnet test tests/SmartUniversity.Schedule.Tests
dotnet test tests/SmartUniversity.DocumentImport.Tests
dotnet test tests/SmartUniversity.Mobile.Tests
```

Фактические прогоны Schedule и то, что на устройстве не запускалось: `docs/SCHEDULE_TESTING.md`. Прогон DocumentImport: `docs/IMPORT_TESTING.md`.

## JWT для других сервисов

Публичный ключ: `src/SmartUniversity.Identity.Api/Keys/jwt-public.pem`  
Подробности: `docs/INTEGRATION.md`.

## Важно

- Реальные пароли БД и приватный JWT-ключ не должны попадать в Git (см. `.gitignore`).
- Schedule API и экраны расписания в мобильном клиенте реализованы.
- DocumentImport API и экраны импорта в том же мобильном приложении реализованы. Карточка «Импорт расписания» открывает маршрут `document-import`. Учебные файлы: `samples/document-import`. Реальных расписаний ПГУ в репозитории нет.
- Elibrary остаётся заглушкой: отдельного сервиса и экрана у него нет.
