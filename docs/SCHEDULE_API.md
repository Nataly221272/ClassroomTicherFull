# Schedule API

Базовый URL профиля `http`: `http://localhost:5081`.  
Swagger в среде Development: `http://localhost:5081/swagger`.  
Проверка без токена: `GET /health` отвечает `{ status, service, utc }`.

Остальные маршруты требуют `Authorization: Bearer`. Нет токена или токен не проходит проверку — 401. Чужое занятие, чужая история и чужой пакет импорта для вызывающего выглядят как отсутствующие: 404. Списки дня, недели и периода у другого преподавателя — это его собственные записи, поэтому пустой список приходит с 200, а не 404.

JSON: имена в camelCase, `null` не пишутся (`WhenWritingNull`). Ошибки — Problem Details. Конфликт времени — 409, `application/problem+json`, список занятий в расширении `lessons`.

Идентификатор преподавателя из тела не читается. Его нет в `CreateLessonRequest`, `UpdateLessonRequest` и `ImportScheduleRequest`.

## Расписание

Все маршруты ниже — `api/schedule`. Фильтр списка, где он есть: `subject`, `subjectId`, `group`, `groupId`, `lessonType`, `lessonTypeId`, `classroom`, `classroomId`, `status`, `search`. Сравнение текстовых фильтров — вхождение без учёта регистра.

| Метод и путь | Смысл | Коды |
|---|---|---|
| `GET /settings` | Учебная неделя владельца, `academicWeekStart` | 200 |
| `PUT /settings` | Сохранить `academicWeekStart` | 200, 400 |
| `GET /today?offsetMinutes=` | День по UTC плюс смещение в минутах, от −840 до 840 | 200, 400 |
| `GET /day?date=yyyy-MM-dd` | Один день. Дата обязательна | 200, 400 |
| `GET /week?date=` | Понедельник–воскресенье вокруг даты. Неделя начинается с понедельника | 200, 400 |
| `GET /period?from=&to=` | Диапазон не длиннее 366 дней | 200, 400 |
| `GET /next?from=` | Ближайшее `Scheduled` с `startsAt` не раньше `from`. Если занятий нет — 204. Без `from` берётся текущий момент UTC | 200, 204, 400 |
| `POST /check-conflicts` | Тело: `startsAt`, `endsAt`, необязательный `excludeLessonId`. Ответ: `hasConflict` и список | 200, 400 |
| `POST /import` | Пакет JSON. Первая успешная обработка — 201, повтор завершённого пакета — 200 | 200, 201, 400, 404, 409 |
| `GET /import/history` | Пакеты текущего владельца | 200 |

## Занятия

`api/lessons`.

| Метод и путь | Смысл | Коды |
|---|---|---|
| `GET /{id}` | Карточка | 200, 404 |
| `POST /` | Создать. Тело: дисциплина, вид, аудитория, группы, дата и время либо `pairNumber`, необязательные тема, заметки, `externalId`, `confirmConflicts` | 201, 400, 409 |
| `PUT /{id}` | Правка. Пустые поля, которые не переданы, не затирают карточку, кроме явных `clearTopic` и `clearNotes`. `applyToSeries` правит остальные занятия серии. Перенос даты и времени пишет историю `Rescheduled` | 200, 400, 404, 409 |
| `DELETE /{id}` | Удалить. История остаётся | 204, 404 |
| `POST /recurring` | Серия до `validTo`. `repeat`: `Weekly` (если поле пустое), `Biweekly`, `Numerator`, `Denominator`. Дни — `dayOfWeek` или `daysOfWeek` (0–6, воскресенье 0). Не больше 40 занятий и 366 дней | 201, 400, 409 |
| `POST /{id}/cancel` | Статус `Cancelled`. Слот освобождается | 200, 404 |
| `POST /{id}/complete` | Статус `Completed`. Занятие по-прежнему занимает слот | 200, 400, 404 |
| `GET /{id}/history` | Строки `Created`, `Updated`, `Rescheduled`, `Cancelled`, `Restored`, `Deleted`, `Imported`, `Completed`, `SeriesUpdated`. У записи есть предыдущий и новый снимок, где сервис их записал | 200, 404 |

Если указан номер пары, время занятия берётся из строки звонков этого владельца. Неизвестная пара — 400. Своё время без пары передаётся полями `startsAt` и `endsAt`.

Без `confirmConflicts` пересечение не сохраняется и возвращает 409 со списком занятий. С флагом запись сохраняется. Касание конца и начала конфликтом не считается.

## Справочники

| Метод и путь | Смысл |
|---|---|
| `GET /api/lesson-types` | Шесть общих видов. Нужен токен, владелец не фильтрует |
| `GET /api/subjects` | Дисциплины текущего преподавателя |
| `GET /api/groups` | Его группы |
| `GET /api/classrooms` | Его аудитории |
| `GET /api/bell-schedule` | Его звонки |
| `POST /api/bell-schedule` | Пара: `pairNumber`, `startsAt`, `endsAt`, необязательное `name`. Повтор номера — 409 |
| `PUT /api/bell-schedule/{id}` | Изменить пару |

Дисциплина, группа и аудитория при создании занятия и при импорте ищутся у владельца и создаются, если их ещё нет. Отдельных POST для этих трёх справочников в контроллерах нет.

## Импорт

Правила пакета, идемпотентности и ручной правки — в `docs/SCHEDULE_IMPORT_CONTRACT.md`. Образец тела — `samples/schedule-import.json`.
