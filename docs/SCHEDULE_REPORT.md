# Отчёт: Schedule Service

## Цель

Личное расписание преподавателя Smart University: сервис на порту 5081, который принимает только JWT Identity, и экраны этого расписания в уже существующем `SmartUniversity.Mobile`. Своей регистрации у Schedule нет. Word и PDF сервис не разбирает.

## Стек

- .NET 10, ASP.NET Core, EF Core 10.0.5, Npgsql.EF 10.0.0, JWT Bearer 10.0.5, Swashbuckle 10.1.0.
- PostgreSQL задуман как база `smart_university_schedule`. В этой среде она не создана.
- Тесты API: xUnit, `Microsoft.AspNetCore.Mvc.Testing`, EF InMemory.
- Клиент: .NET MAUI, CommunityToolkit.Mvvm, `sqlite-net-pcl` 1.9.172, Plugin.LocalNotification 13.0.0.
- Цели клиента: `net10.0-android` и `net10.0-windows10.0.19041.0`.

## Архитектура

Identity выпускает токен. Schedule проверяет его публичным ключом и берёт преподавателя из `NameIdentifier`, затем из `sub`. Все занятия, справочники кроме видов, серии, звонки и пакеты импорта принадлежат этому идентификатору.

Мобильный клиент ходит в Identity на 5080 и в Schedule на 5081 через `IApiClient`. Идентификатор в запросы Schedule не подставляется. Подробности: `docs/SCHEDULE_ARCHITECTURE.md`.

## База

Строка подключения в `appsettings.json` указывает на `localhost:5432`, базу `smart_university_schedule`, пользователя `postgres` и пароль `CHANGE_ME`. Этот пароль локальный PostgreSQL не принял. Миграции сгенерированы и лежат в `src/SmartUniversity.Schedule.Api/Migrations`, к серверу не применялись. Секрет задаётся user secrets, идентификатор `c4e8a1d2-6b37-4f90-8c15-9a2e7d5b41f6`.

Четыре миграции: начальная схема, владельцы справочников и статус «проведено», серии с числителем и знаменателем и историей, внешний идентификатор и ключ идемпотентности. Состав таблиц и индексов: `docs/SCHEDULE_DATABASE.md`.

При успешном подключении старт API вызывает `MigrateAsync`. Пока базы нет, процесс на этом останавливается. Автотесты до PostgreSQL не доходят.

## Функции

- День, сегодня (со смещением от UTC), неделя с понедельника, период до 366 дней, ближайшее занятие.
- Создание, правка, удаление, перенос, отмена, отметка «проведено».
- Серия: каждую неделю, через неделю, числитель и знаменатель от учебной недели владельца. Правка одного занятия или всей серии.
- Несколько групп у одного занятия.
- Конфликт времени: 409 и список пересечений; с `confirmConflicts` запись сохраняется. Касание границ не конфликт. Отмена слот освобождает, «проведено» слот занимает. Дольше 12 часов сохранить нельзя.
- Звонки в базе. Если указан номер пары, время берётся из неё, а не из константы в коде.
- История со старым и новым снимком, она остаётся после удаления занятия.
- Импорт уже распознанного JSON: создание, обновление только по `externalId`, пропуск неоднозначных строк, идемпотентность пакета, защита ручной правки. Контракт: `docs/SCHEDULE_IMPORT_CONTRACT.md`.

## REST

Порт 5081, Swagger `/swagger` в Development, здоровье `GET /health` без токена. Остальное требует bearer. Таблица маршрутов: `docs/SCHEDULE_API.md`.

Чужое занятие по идентификатору — 404. Список недели другого преподавателя — его собственный список, в тесте он пустой и приходит с 200.

## Мобильный интерфейс

Вкладка «Расписание», заголовок «Моё расписание», день, неделя, карточка, подробности, создание, редактирование, история импорта. С экрана настроек Identity выбирается напоминание за 5, 10, 15, 30 или 60 минут. Офлайн-кеш SQLite разделяет пользователей по идентификатору из токена и пишет дату последней синхронизации. Локальные уведомления Android описаны в коде и в манифесте.

Снимков экрана нет: приложение в этих прогонах не запускалось, ни на Windows, ни на Android.

## Интеграция с Identity и будущим DocumentImport

Вход, обновление токена, профиль и `UserSettings` остаются в Identity. Schedule только проверяет JWT. Настройки напоминания клиент читает и пишет через Identity; сервер Identity подставляет `userId` из токена.

DocumentImport в репозитории — пустой модуль, отдельного API нет, адрес в клиенте совпадает с Identity. Будущий разбор документа должен отдать JSON контракта импорта и вызвать `POST /api/schedule/import`. Schedule сам файл не читает. Образец тела, не результат прогона: `samples/schedule-import.json`.

Elibrary и Science тоже заглушки. Вкладка «Наука» показывает текст «Модуль находится в разработке».

## Тесты

`docs/SCHEDULE_TESTING.md`.

- Schedule.Tests: 46 пройдено, 0 упало. Сценарии 1–16, 18, 19 и 21 из этого прогона.
- Identity.Tests: 9 пройдено, 0 упало.
- Mobile.Tests: первый запуск не стартовал из-за дубликата `appicon` в тестовом проекте. После правки тестового csproj — 7 пройдено, 0 упало. Из них 3 теста кеша и 4 теста напоминаний, оба набора вызывают код.
- Сценарии 17 и 20 на устройстве не выполнялись.

## Сборка

- `dotnet build` проекта Schedule API: 0 ошибок.
- MAUI `-f net10.0-windows10.0.19041.0`: 0 ошибок. Есть предупреждение NU1903 у SQLitePCLRaw 2.1.2.
- MAUI `-f net10.0-android`: XA5300, каталог Android SDK не найден.

## Ограничения

- База `smart_university_schedule` не создана, миграции не применены, живой API на 5081 в этих прогонах не поднимался.
- Android-клиент не собран и не запускался. Разрешение уведомлений и показ напоминания на устройстве не проверены. `UseLocalNotification()` в `MauiProgram.cs` не подключён, переход по нажатию на уведомление не реализован.
- Офлайн-сообщение и обновление списка после появления сети на экране не проверялись. Проверен вызов SQLite-кеша.
- DocumentImport не принимает файлы и не вызывает импорт.
- Снимков приложения нет.

## Файлы

`git status` в `E:\classroom teacher` показывает всё дерево как неотслеживаемое. Коммита, с которым можно сравнить правки, нет, поэтому ниже список файлов, которые в дереве есть. Код API и экраны в шаге документации не менялся.

Документация и образец, записанные сейчас:

- `E:\classroom teacher\README.md` — дополнен запуск Schedule, порт 5081 и секреты
- `E:\classroom teacher\docs\SCHEDULE_ARCHITECTURE.md`
- `E:\classroom teacher\docs\SCHEDULE_DATABASE.md`
- `E:\classroom teacher\docs\SCHEDULE_API.md`
- `E:\classroom teacher\docs\SCHEDULE_IMPORT_CONTRACT.md` — прежний контракт, добавлена ссылка на образец
- `E:\classroom teacher\docs\SCHEDULE_MOBILE_INTEGRATION.md`
- `E:\classroom teacher\docs\SCHEDULE_TESTING.md`
- `E:\classroom teacher\docs\SCHEDULE_REPORT.md`
- `E:\classroom teacher\samples\schedule-import.json`

Документы Identity `docs\ARCHITECTURE.md`, `API.md`, `DATABASE.md`, `INTEGRATION.md`, `TESTING.md` на месте и не переписывались.

Проект `src\SmartUniversity.Schedule.Api`: `Program.cs`, `SmartUniversity.Schedule.Api.csproj`, `appsettings.json`, `appsettings.Development.json`, `Properties\launchSettings.json`, `Keys\.gitkeep`, `Configuration\CurrentUser.cs`, `JwtKeyProvider.cs`, `JwtOptions.cs`, `Data\ScheduleDbContext.cs`, `ScheduleDbContextFactory.cs`, контроллеры `Health`, `Schedule`, `Lessons`, `Subjects`, `Groups`, `Classrooms`, `BellSchedules`, `LessonTypes`, `ControllerResults`, модели `Lesson`, `LessonGroup`, `LessonSeries`, `LessonType`, `LessonChangeHistory`, `Subject`, `StudentGroup`, `Classroom`, `BellSchedule`, `ScheduleSettings`, `ImportBatch`, `ScheduleVocabulary`, сервисы `LessonService`, `LessonService.Editing`, `LessonMapper`, `ImportBatchService`, `ImportSlot`, `LessonChangeHistoryService`, `ScheduleSettingsService`, `WeekCalendar`, `BellScheduleService`, `SubjectService`, `StudentGroupService`, `ClassroomService`, `LessonTypeService`, `ServiceResult`, DTO в `DTOs\`, миграции `20261216130207_InitialCreate`, `20261216132436_CatalogOwnersAndCompletedStatus`, `20261216133724_SeriesParityConflictsAndHistory`, `20261216135441_ImportExternalIdAndIdempotency` и `ScheduleDbContextModelSnapshot.cs`.

Тесты: `tests\SmartUniversity.Schedule.Tests` (`ScheduleApiTests.cs`, `ImportTests.cs`, `TwoWeekScenarioTests.cs`, `HealthTests.cs`, `ScheduleApiFactory.cs`, семь JSON в `Fixtures\import`), `tests\SmartUniversity.Mobile.Tests` (`ScheduleCacheTests.cs`, `LessonReminderTests.cs`, `SmartUniversity.Mobile.Tests.csproj`). Проект мобильных тестов указан в `SmartUniversity.sln`.

Модуль `src\SmartUniversity.Mobile\Modules\Schedule`: страницы вкладки, дня, недели, карточки, создания, правки, подробностей и истории импорта, модели, `ScheduleModule`, `ScheduleRoutes`, `ScheduleApiService`, `ScheduleCache`, `ScheduleFeed`, `LessonReminderService`.

Файлы клиента вне этого модуля, которые расписание использует и которые тоже есть в дереве: `Core\Authentication\AccessTokenUser.cs`, `AuthSession.cs`, `Core\Configuration\ServiceEndpoints.cs`, `Core\Networking\ApiClient.cs`, `Modules\Identity\Services\IdentityApiService.cs`, `ViewModels\HomeViewModel.cs`, `ReminderOption.cs`, `SettingsViewModel.cs`, `Views\HomePage.xaml`, `SettingsPage.xaml`, `Platforms\Android\AndroidManifest.xml`, `SmartUniversity.Mobile.csproj`. `MauiProgram.cs` и `AppShell.xaml` в дереве есть и под Schedule не переписывались.
