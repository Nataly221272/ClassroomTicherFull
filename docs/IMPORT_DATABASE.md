# База DocumentImport

Имя в строке подключения: `smart_university_document_import`.

Ключ: `ConnectionStrings:DocumentImportDatabase`. В `appsettings.json` пароль — заглушка `CHANGE_ME`. Рабочий пароль задаётся User Secrets, идентификатор проекта `a7c3e1b4-2d58-4f6a-9c01-8e4b6d2a91f3`.

```powershell
cd src/SmartUniversity.DocumentImport.Api
dotnet user-secrets set "ConnectionStrings:DocumentImportDatabase" "Host=localhost;Port=5432;Database=smart_university_document_import;Username=postgres;Password=ВАШ_ПАРОЛЬ"
dotnet ef database update --project src/SmartUniversity.DocumentImport.Api
```

## Что сделано с PostgreSQL

Миграция создана: `src/SmartUniversity.DocumentImport.Api/Migrations/20261217081459_InitialCreate.cs`.

`dotnet ef database update` до сервера `localhost:5432` дошёл и получил `28P01`: пользователь `postgres` не прошёл проверку пароля. База `smart_university_document_import` не создана, миграция к серверу не применена. Пароль не подбирался.

Пока секрета нет, `dotnet run` дойдёт до `MigrateAsync` и остановится на той же ошибке подключения. Автотесты PostgreSQL не открывают: фабрика подменяет контекст на EF InMemory.

## Таблицы

| Таблица | Содержание |
|---|---|
| `Documents` | Файл пользователя, SHA-256, путь, мягкое удаление |
| `ImportJobs` | Очередь и снимок профиля, звонков, периода, ключа Schedule |
| `ExtractedLessons` | Строка результата, статус, внешний идентификатор |
| `ImportWarnings` | Замечания строки или задания |
| `RecognitionTemplates` | Пять шаблонов, `HasData` с идентификаторами 1–5 |
| `ImportResults` | Ответ Schedule или причина недоставки |
| `TeacherSpellings` | Псевдонимы и карточки однофамильцев пользователя |

Уникальный фильтрованный индекс `(UserId, Sha256)` при `IsDeleted = false` создаётся только для Npgsql. На InMemory его нет: тесты проверяют повтор в коде контроллера.

Удаление документа каскадом удаляет задания, строки, предупреждения и итоги отправки. Файл на диске удаляется, только если путь лежит внутри каталога хранения.
