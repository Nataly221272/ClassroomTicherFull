# Прогоны Schedule

Ниже только команды, которые выполнялись в этой среде. Эмулятор, устройство и снимки экрана не запускались.

## Schedule.Tests

```powershell
dotnet test tests/SmartUniversity.Schedule.Tests/SmartUniversity.Schedule.Tests.csproj --logger "console;verbosity=normal"
```

Результат: всего 46, пройдено 46, упавших 0. Время прогона около 8,3 с. Контекст — EF InMemory, PostgreSQL не открывался.

В этом прогоне есть `TwoWeekScenarioTests` на данных с 7 по 20 декабря 2026 (окно 14 дней):

| № | Что проверял тест | Имя |
|---|---|---|
| 1 | Сегодня — только текущий день | `Scenario01_Today_Returns_Only_The_Current_Day` |
| 2 | Неделя не содержит другую неделю | `Scenario02_Week_Returns_Seven_Days_And_Not_The_Other_Week` |
| 3 | Добавление | `Scenario03_Add_Lesson_Appears_In_The_Two_Week_Period` |
| 4 | Правка | `Scenario04_Edit_Changes_The_Lesson_And_Keeps_The_Rest` |
| 5 | Удаление и история | `Scenario05_Delete_Removes_The_Lesson_And_Keeps_History` |
| 6 | Перенос, старая и новая даты в истории | `Scenario06_Reschedule_Moves_The_Lesson_Inside_The_Two_Weeks` |
| 7 | Отмена освобождает слот | `Scenario07_Cancel_Releases_The_Slot_And_Writes_History` |
| 8 | Серия на оба понедельника | `Scenario08_Series_Covers_Both_Weeks_And_Updates_Together` |
| 9 | Группы ИС-21 и ИС-22 | `Scenario09_Lesson_Keeps_Several_Groups` |
| 10 | Накладка 409, вторая запись не появляется | `Scenario10_Overlap_Does_Not_Save_Without_Confirmation` |
| 11 | Импорт JSON на 8 и 15 декабря | `Scenario11_Import_Json_Adds_Lessons_In_Both_Weeks` |
| 12 | Повтор ключа не дублирует | `Scenario12_Repeating_The_Same_Import_Does_Not_Duplicate` |
| 13 | Обновление по `externalId` | `Scenario13_Second_Import_Updates_By_ExternalId` |
| 14 | Фильтр по дисциплине и группе | `Scenario14_Filter_By_Subject_And_Group` |
| 15 | Ближайшее занятие; после последнего — 204 | `Scenario15_Next_Lesson_Is_The_Nearest_Scheduled_One` |
| 16 | История, прежнее и новое значение | `Scenario16_History_Stores_Previous_And_New_Values` |
| 18 | Чужое занятие и его история — 404; неделя и период другого преподавателя — 200 и пустые | `Scenario18_Other_Teachers_Lesson_Is_NotFound` |
| 19 | Без токена today, week, next, day, period, занятие и импорт — 401 | `Scenario19_Requests_Without_A_Token_Are_Unauthorized` |
| 21 | Повторный импорт не затирает ручную тему | `Scenario21_Repeat_Import_Does_Not_Overwrite_A_Manual_Edit` |

Остальные тесты того же прогона — прежние `HealthTests`, `ScheduleApiTests` и `ImportTests`. Отдельного теста с номером 17 или 20 в Schedule.Tests нет: это офлайн и уведомления клиента.

## Identity.Tests

```powershell
dotnet test tests/SmartUniversity.Identity.Tests/SmartUniversity.Identity.Tests.csproj
```

Результат: пройдено 9, не пройдено 0, пропущено 0, всего 9.

## Mobile.Tests

```powershell
dotnet test tests/SmartUniversity.Mobile.Tests/SmartUniversity.Mobile.Tests.csproj
```

Первый запуск остановился на сборке: `Microsoft.Maui.Resizetizer` сообщил о дубликате имени `appicon` у тестового проекта, который ссылается на MAUI-приложение. Тесты в этом запуске не стартовали.

После цели `SkipInheritedMauiImages` в `tests/SmartUniversity.Mobile.Tests/SmartUniversity.Mobile.Tests.csproj` повтор той же команды: всего 7, пройдено 7, упавших 0. Около 22 с.

Из них код кеша вызывали 3 теста `ScheduleCacheTests`: раздельные ряды двух пользователей, 14 дней по неделям, удаление занятия, которого нет в новом диапазоне, своё время синхронизации.

Код напоминаний вызывали 4 теста `LessonReminderTests`: запись только для `sub` токена, перенос и отмена меняют строку SQLite, значения 5, 10, 15, 30 и 60 сохраняются, 45 записывается как 15, `Sync` и `Clear` выполняются. Системное уведомление Android эти тесты не показывают: они идут на TFM `net10.0-windows10.0.19041.0`.

## Сборка

```powershell
dotnet build src/SmartUniversity.Schedule.Api/SmartUniversity.Schedule.Api.csproj
```

0 ошибок. Предупреждение NU1903 у `Microsoft.OpenApi` 2.3.0.

```powershell
dotnet build src/SmartUniversity.Mobile/SmartUniversity.Mobile.csproj -f net10.0-windows10.0.19041.0
```

0 ошибок. Предупреждения NU1903 у `SQLitePCLRaw.lib.e_sqlite3` 2.1.2 и пакета `.android` той же версии (GHSA-2m69-gcr7-jv3q).

```powershell
dotnet build src/SmartUniversity.Mobile/SmartUniversity.Mobile.csproj -f net10.0-android
```

Ошибка XA5300: каталог Android SDK не найден. `ANDROID_SDK_ROOT` и `ANDROID_HOME` в сеансе не заданы, `adb` и `emulator` в PATH нет.

## Что не выполнялось

Сценарий 17, офлайн-экран: сообщение «нет сети» и обновление списка после восстановления связи на устройстве или в окне приложения не запускались.

Сценарий 20, уведомление Android и системное разрешение: на устройстве не запускались. Сборка Android не прошла.

Снимков экрана нет: UI не запускался.
