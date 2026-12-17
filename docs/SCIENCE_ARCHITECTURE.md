# Архитектура Science Service

Science Service хранит личный список научных трудов преподавателя. Это отдельный ASP.NET Core проект `src/SmartUniversity.Science.Api` в том же решении, что Identity, Schedule и DocumentImport. Порт HTTP `5083`, HTTPS `7083`. База только `smart_university_science`.

Сервис не ходит в eLIBRARY, ORCID, Crossref, OpenAlex и не разбирает HTML. ORCID, Crossref, OpenAlex, BibTeX и RIS допустимы как подпись источника в уже готовых данных. Импорт принимает JSON контракта `schemaVersion` `1.0`.

## Состав

| Часть | Путь |
|---|---|
| API | `src/SmartUniversity.Science.Api` |
| Тесты | `tests/SmartUniversity.Science.Tests` |
| Мобильный модуль | `src/SmartUniversity.Mobile/Modules/Science` |
| Примеры | `samples/publications-import.json`, `samples/publications-demo.json`, `samples/reports/` |

Слои API: контроллеры, сервисы публикаций, импорта, статистики и отчётов, EF Core `ScienceDbContext`. Идентификатор преподавателя берётся из проверенного JWT (`ClaimTypes.NameIdentifier` или `sub`). Тело запроса не подменяет его, кроме импорта администратором в явно указанный список.

JWT проверяется публичным ключом `Keys/jwt-public.pem`, издатель `SmartUniversity.Identity`, аудитория `SmartUniversity`, `KeyId` `smart-university-identity`. Приватного ключа у Science нет. Файлы `*.pem` не коммитятся.

При старте, если провайдер реляционный, вызывается `MigrateAsync`. В тестах контекст заменяется на EF InMemory, и PostgreSQL не нужен.

Отчёты: DOCX через DocumentFormat.OpenXml, XLSX через ClosedXML, PDF через PDFsharp. Для кириллицы в PDF вшит Open Sans (`Fonts/OpenSans-Regular.ttf`, Apache 2.0). Docker, Kubernetes, RabbitMQ и Redis не используются.
