# Архитектура Schedule Service

Schedule Service — личное расписание одного преподавателя. Владелец каждой записи берётся из JWT, который выпускает Identity. Отдельной регистрации в Schedule нет.

## Проекты

| Проект | Роль |
|---|---|
| `src/SmartUniversity.Schedule.Api` | ASP.NET Core, EF Core, Npgsql, порт 5081 |
| `src/SmartUniversity.Contracts` | Общие DTO Identity. Расписание свои DTO держит в API |
| `src/SmartUniversity.Mobile` | Экраны расписания внутри уже существующего MAUI-приложения |
| `tests/SmartUniversity.Schedule.Tests` | HTTP-тесты API на EF InMemory |
| `tests/SmartUniversity.Mobile.Tests` | Вызовы `ScheduleCache` и `LessonReminderService` |

DocumentImport, Elibrary и Science в решении не реализованы. В мобильном клиенте их модули пустые, а адреса в `ServiceEndpoints` указывают на Identity.

## Границы

```
Преподаватель
    │
    ▼
SmartUniversity.Mobile
    │  IApiClient, bearer access token
    ├──────────────────────────► Identity API :5080
    │                            регистрация, вход, профиль, UserSettings
    │
    └──────────────────────────► Schedule API :5081
                                 расписание, серии, звонки, импорт JSON
```

Schedule не ходит в базу Identity. Он проверяет подпись токена публичным ключом `Keys/jwt-public.pem`, issuer `SmartUniversity.Identity`, audience `SmartUniversity`, `KeyId` `smart-university-identity`. Идентификатор преподавателя читает `CurrentUser`: сначала `ClaimTypes.NameIdentifier`, затем `sub`. Пустой идентификатор даёт 401.

Тела создания, изменения и импорта не содержат поля преподавателя. `OwnerUserId` выставляется на сервере. В ответах `ownerUserId` есть: это владелец уже сохранённой записи, а не входной параметр.

## Состав API

Контроллеры:

- `HealthController` — `GET /health` без авторизации.
- `ScheduleController` — день, сегодня, неделя, период, ближайшее занятие, настройки учебной недели, проверка конфликта, импорт.
- `LessonsController` — карточка, создание, правка, удаление, серия, отмена, «проведено», история.
- `SubjectsController`, `GroupsController`, `ClassroomsController`, `BellSchedulesController`, `LessonTypesController` — справочники.

Сервисы: `LessonService` (часть правки в `LessonService.Editing.cs`), `ImportBatchService`, `LessonChangeHistoryService`, каталоги и `ScheduleSettingsService`.

При старте, если контекст реляционный, вызывается `MigrateAsync`. Тесты подменяют контекст на InMemory, для него вызывается `EnsureCreated`, а не миграция PostgreSQL.

## Мобильный модуль

Экраны подключены через `ScheduleModule.RegisterServices` и `RegisterRoutes`. `MauiProgram.cs` и `AppShell.xaml` под это не переписывались. Вкладка — `ScheduleTabPage` в пространстве имён `SmartUniversity.Mobile.Modules.Schedule`, маршрут оболочки `//main/schedule`. Карточка «Моё расписание» на главной Identity открывает этот маршрут.

Клиент не подставляет чужой идентификатор в URL и тела. Локальный кеш и напоминания берут пользователя из `sub` access token (`AccessTokenUser`), не из поля `userId` ответа входа.

## Что Schedule не делает

- Не разбирает Word и PDF. Принимает уже распознанный JSON, контракт в `docs/SCHEDULE_IMPORT_CONTRACT.md`.
- Не ведёт пользователей и пароли.
- Не создаёт базу `smart_university_schedule` сам, если сервер PostgreSQL её не отдал. Миграции в репозитории есть, к базе они не применялись.
