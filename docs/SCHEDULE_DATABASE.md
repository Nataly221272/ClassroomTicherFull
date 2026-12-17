# База Schedule

Провайдер: PostgreSQL через `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.0 и EF Core 10.0.5.

Строка `ConnectionStrings:ScheduleDatabase` в `src/SmartUniversity.Schedule.Api/appsettings.json`:

```
Host=localhost;Port=5432;Database=smart_university_schedule;Username=postgres;Password=CHANGE_ME
```

Пароль `CHANGE_ME` — заглушка. При проверке локального PostgreSQL он не подошёл. База `smart_university_schedule` не создавалась, `dotnet ef database update` к серверу не применялся.

Рабочий пароль задаётся user secrets проекта (`UserSecretsId` `c4e8a1d2-6b37-4f90-8c15-9a2e7d5b41f6`):

```powershell
cd src/SmartUniversity.Schedule.Api
dotnet user-secrets set "ConnectionStrings:ScheduleDatabase" "Host=localhost;Port=5432;Database=smart_university_schedule;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```

Фабрика проектирования `ScheduleDbContextFactory` читает `appsettings.json`, необязательный `appsettings.Development.json`, user secrets и переменные среды. Команда `migrations add` живую базу не требует. Команда `database update` и старт API требуют доступный PostgreSQL: в `Program.cs` для реляционного провайдера вызывается `MigrateAsync`.

Имена столбцов PascalCase. `Guid` — `uuid`, `DateTimeOffset` — `timestamptz`, `DateOnly` — `date`, `TimeOnly` — `time`.

## Миграции в исходниках

Каталог `src/SmartUniversity.Schedule.Api/Migrations`. Ни одна не применялась к PostgreSQL.

| Миграция | Что добавляет |
|---|---|
| `20261216130207_InitialCreate` | Типы занятий, дисциплины, группы, аудитории, звонки, занятия, связь занятия с группами, пакет импорта, история |
| `20261216132436_CatalogOwnersAndCompletedStatus` | Владелец у справочников, статус `Completed` |
| `20261216133724_SeriesParityConflictsAndHistory` | Серия, учебная неделя, история со старым и новым снимком |
| `20261216135441_ImportExternalIdAndIdempotency` | `ExternalId`, `ImportedAt`, `ManuallyEditedAt`, `IdempotencyKey`, `ResultJson` |

## Таблицы

`LessonTypes` — общий справочник, не привязан к преподавателю. В миграции шесть строк: Lecture «Лекция», Practice «Практика», Laboratory «Лабораторная», Consultation «Консультация», Exam «Экзамен», Other «Другое». Код уникален.

`Subjects`, `StudentGroups`, `Classrooms`, `BellSchedule`, `ScheduleSettings`, `LessonSeries`, `Lessons`, `ImportBatches` принадлежат `OwnerUserId` (до 450 символов). Уникальность имени дисциплины, имени группы, пары «корпус + аудитория» и номера пары звонка действует внутри владельца.

`Lessons` хранит дату, интервал `StartsAt`/`EndsAt`, тему, заметки, статус, необязательные `SeriesId`, `BellScheduleId`, `ExternalId` (до 128 символов), `ImportedAt`, `ManuallyEditedAt`. Статусы, которые пишет код: `Scheduled`, `Cancelled`, `Completed`.

`LessonGroups` связывает занятие и группу. У занятия может быть несколько групп. Предел в правилах сервиса — 20 групп.

`LessonSeries.Repeat` ограничен проверкой: `Weekly`, `Biweekly`, `Numerator`, `Denominator`.

`LessonChangeHistory` хранит тип изменения, текст, JSON предыдущих и новых значений. `LessonId` обнуляется при удалении занятия (`SetNull`). `RecordedLessonId` остаётся без внешнего ключа, поэтому история переживает удаление карточки.

`ImportBatches` хранит источник, ключ идемпотентности (до 200 символов) и `ResultJson`.

Частичные уникальные индексы создаются только если `Database.IsNpgsql()`:

- `(OwnerUserId, ExternalId)` где `ExternalId IS NOT NULL`
- `(OwnerUserId, IdempotencyKey)` где `IdempotencyKey IS NOT NULL`

На EF InMemory такие индексы не строятся: несколько `NULL` там считаются дубликатом.

## Правила, которые опираются на схему

Конфликт времени ищется среди занятий того же владельца со статусом `Scheduled` или `Completed`. `Cancelled` слот не занимает. Пересечение: `StartsAt < конец` и `EndsAt > начало`. Касание границ конфликтом не является. Длительность не больше 12 часов, конец позже начала.

Чётность числителя и знаменателя считается от `ScheduleSettings.AcademicWeekStart` этого владельца, не от константы в коде. Неделя 0, семь дней от этой даты включительно, — числитель. Для `Biweekly` якорь — `ValidFrom` серии.

Тесты Schedule подменяют `ScheduleDbContext` на InMemory с именем `ScheduleTests_{guid}` и PostgreSQL не открывают.
