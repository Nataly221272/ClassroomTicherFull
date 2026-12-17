# Связь с Identity и Schedule

## Identity

На `POST /api/import/start` сервис вызывает `GET {IdentityBaseUrl}api/profile` с тем же bearer. По умолчанию база — `http://localhost:5080/`. Из ответа берутся фамилия, имя и отчество. Они записываются в задание. Фоновый обработчик токен не хранит и профиль повторно не запрашивает.

Недоступный Identity не даёт создать задание: `503`.

## Schedule: настройки

На старте читаются учебная неделя и список звонков. Они тоже снимаются в задание (`AcademicWeekStart`, `BellsJson`). Ошибка этого чтения не отменяет очередь: в `ContextWarning` остаётся текст, пары без времени не заполняются, числитель и знаменатель не раскладываются по датам.

## Schedule: пакет

Отправка — только `POST /api/import/send`, и только подтверждённые, не исключённые строки. Вызов Schedule: `POST /api/schedule/import`. Контракт берётся из `docs/SCHEDULE_IMPORT_CONTRACT.md`, не из примера полей в исходном промпте.

В тело входят `batchId`, `idempotencyKey`, `source` (исходное имя файла), `sourceType = Json`, `confirmConflicts = false`, `overwriteManualEdits = false` и массив `lessons`.

Поля строки: `subjectName`, `lessonTypeCode`, `room`, `building`, `groupNames`, `pairNumber`, `lessonDate`, `startsAt`, `endsAt`, `utcOffsetMinutes`, `notes`, `externalId`.

Поля примера из промпта (`importBatchId`, `sourceName`, `teacherId`, `date`, `startTime`, `groups`, `classroom`, `comment`) не отправляются. Владелец занятия — пользователь токена на стороне Schedule. `teacherId` в JSON пакета нет.

Коды вида: Лекция `Lecture`, Практика `Practice`, Лабораторная `Laboratory`, Консультация `Consultation`, Экзамен `Exam`, иное распознанное название `Other`.

`externalId` — `di-` и первые 32 шестнадцатеричных символа SHA-256 от `documentId|sourcePosition|weekKind|groups`. Ключ идемпотентности задания — `di-` и идентификатор задания без дефисов. `batchId` — новый `Guid` на задание. Правка уже отправленного результата создаёт ревизию с новым ключом и новым пакетом, но с теми же `externalId`, чтобы Schedule обновил строки, а не добавил вторую копию.

Повтор `send` с тем же ключом не создаёт второй пакет: Schedule возвращает сохранённый итог (`200`, в тесте `skipped = 2`). Первая доставка в подставном шлюзе даёт `created = 2`.

Если Schedule не ответил, строки и ключ остаются. Статус задания — `SendFailed`, HTTP — `503`. Следующий `send` использует тот же ключ. Уже доставленное задание повторная ошибка сети обратно в `SendFailed` не переводит.

Смещение времени по умолчанию — 120 минут (`DefaultUtcOffsetMinutes`). `startsAt` и `endsAt` собираются из даты, часов и этого смещения. Если часов нет, поля времени в пакет не пишутся, номер пары остаётся.
