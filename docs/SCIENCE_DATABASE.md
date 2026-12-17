# База Science

Имя базы: `smart_university_science`. Другие базы сервисов не используются. Строка `ConnectionStrings:ScienceDatabase` в `appsettings.json` содержит пароль-заглушку `CHANGE_ME`. Рабочий пароль задаётся User Secret, идентификатор `e3b7c9a1-4f26-4d58-9b70-6a1c8e5d2f34`.

```powershell
cd src/SmartUniversity.Science.Api
dotnet user-secrets set "ConnectionStrings:ScienceDatabase" "Host=localhost;Port=5432;Database=smart_university_science;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```

```sql
CREATE DATABASE smart_university_science;
```

Миграция `src/SmartUniversity.Science.Api/Migrations/20261217101739_InitialCreate.cs` сгенерирована. 17 декабря 2026 (Europe/Chisinau, UTC+2) `dotnet ef database update` дошёл до PostgreSQL на `localhost:5432` и получил `28P01`: пользователь `postgres` не прошёл проверку пароля. База этой командой не создана и миграция к серверу не применена.

## Таблицы

```mermaid
erDiagram
    PublicationTypes ||--o{ Publications : type
    Journals ||--o{ Publications : journal
    Publications ||--o{ PublicationAuthors : authors
    Authors ||--o{ PublicationAuthors : person
    Publications ||--o{ TeacherPublications : list
    Publications ||--o{ PublicationSources : origin
    Publications ||--o{ CitationHistory : citations
    Publications ||--o{ PublicationIndexing : indexes
    Publications ||--o{ PublicationChangeHistory : edits
    Publications ||--o{ DuplicateCandidates : review
    ImportBatches ||--o{ DuplicateCandidates : batch
```

- `PublicationTypes` — 16 видов, идентификаторы 1–16, уникальный `Code`.
- `Journals` — журнал не сливается с другим только по названию. Совпадение по ISSN/EISSN или по названию вместе с издательством либо страной.
- `Authors` — человек. Одинаковые фамилия и инициалы разных полных имён не объединяются.
- `Publications` — общая библиографическая запись. Уникальные фильтрованные индексы по нормализованным DOI и EDN.
- `PublicationAuthors` — порядок авторов и признак корреспондента.
- `TeacherPublications` — личный список. Уникальная пара преподаватель + публикация. Удаление из API снимает только эту связь.
- `PublicationSources` — источник и внешний идентификатор внутри него. Уникальность пары источник + внешний id.
- `CitationHistory` — известное число цитирований. `null` в импорте не пишется и не превращается в ноль.
- `PublicationIndexing` — РИНЦ, ядро РИНЦ, ВАК, Scopus, WoS, RSCI, другое. DOI сам по себе Scopus или WoS не включает.
- `ImportBatches` — пакет. Уникальность преподаватель + источник + внешний id пакета. В `ResultJson` лежит ответ для повтора.
- `PublicationChangeHistory` — кто и что менял. `ProtectedFields` на публикации не даёт импорту затереть ручные поля.
- `ScientificMetrics` — официальные показатели, которые преподаватель ввёл сам. Происхождение `External`, не путать с локальным расчётом.
- `DuplicateCandidates` — пары на ручную проверку. Статусы ожидания, связи, отклонения и слияния.

Авторы и журналы не удаляются из-за того, что их нет в следующей выгрузке.
