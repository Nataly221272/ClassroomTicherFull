# Тестирование

## Автоматические тесты Identity API

Проект: `tests/SmartUniversity.Identity.Tests`.

Запуск:

```powershell
dotnet test tests/SmartUniversity.Identity.Tests/SmartUniversity.Identity.Tests.csproj
```

### Результат (локальный прогон)

| Тест | Результат |
|---|---|
| Register_Then_Login_Returns_Tokens | Passed |
| Duplicate_Register_Returns_Conflict | Passed |
| Login_With_Wrong_Password_Returns_Unauthorized | Passed |
| Profile_Requires_Authorization | Passed |
| Get_And_Update_Own_Profile | Passed |
| Refresh_Rotates_Tokens | Passed |
| Logout_Revokes_Refresh_Token | Passed |
| Upload_Photo_Updates_Profile | Passed |
| Health_Returns_Ok | Passed |

Итого: **9/9 Passed**.

## Ручная проверка API через Swagger / HTTP

Базовый URL: `http://localhost:5080`

| # | Сценарий | Результат |
|---|---|---|
| 1 | GET `/health` | Healthy |
| 2 | POST `/api/auth/register` (`demo_teacher`) | 201, выданы JWT + refresh, role=`Teacher` |
| 3 | Повторная регистрация того же логина | 409 Conflict (покрыто автотестом) |
| 4 | Login с верным паролем | 200 (автотест) |
| 5 | Login с неверным паролем | 401 (автотест) |
| 6 | GET `/api/profile` с Bearer | 200 (автотест) |
| 7 | PUT `/api/profile` | обновление ShortName/Department (автотест) |
| 8 | POST `/api/profile/photo` | PhotoUrl заполнен (автотест) |
| 9 | POST `/api/auth/refresh` + ротация | старый refresh недействителен (автотест) |
| 10 | Logout | refresh отозван (автотест) |
| 11 | GET `/api/profile` без токена | 401 (автотест) |

Доступ к чужому профилю исключён архитектурой API: идентификатор берётся только из JWT, маршрутов вида `/api/profile/{userId}` нет.

## Мобильное приложение

### Сборка

| Цель | Результат |
|---|---|
| `net10.0-windows10.0.19041.0` | **Успешно** (0 ошибок, предупреждения MVVMTK0045 для WinRT) |
| `net10.0-android` | **Не собрано**: на машине отсутствует Android SDK (`XA5300`) |

Для Android установите SDK (Android Studio или cmdline-tools) и повторите:

```powershell
dotnet build src/SmartUniversity.Mobile -f net10.0-android
```

### Ручные сценарии UI

| # | Сценарий | Статус |
|---|---|---|
| 1 | Регистрация через UI | Код готов; полный прогон на эмуляторе — после установки Android SDK |
| 2 | Авторизация | Код готов; API-контракт проверен через HTTP |
| 3 | Сохранение сессии после перезапуска | SecureStorage + refresh реализованы |
| 4 | Выход и очистка токенов | Реализовано в `IdentityApiService` |
| 5 | Карточки-заглушки модулей | Страницы «Модуль находится в разработке» |
| 6 | Подключение демо-страницы модуля | Маршрут `demo/sample` + `docs/INTEGRATION.md` |
| 7 | Недоступность сервера | `ApiException` с сообщением в Login/Home |

## Примечания

- Сценарии на эмуляторе Android не отмечаются как пройденные без фактического запуска.
- Для эмулятора Android API должен быть доступен по `http://10.0.2.2:5080`.
