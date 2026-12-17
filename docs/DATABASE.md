# База данных Identity Service

## Создание

```sql
CREATE DATABASE smart_university_identity;
```

Рекомендуемый сервер: PostgreSQL 17+ (в локальной среде разработки использовался порт `5432`).

Строка подключения задаётся через User Secrets / переменные окружения, не коммитьте реальные пароли.

```powershell
cd src/SmartUniversity.Identity.Api
dotnet user-secrets set "ConnectionStrings:IdentityDatabase" "Host=localhost;Port=5432;Database=smart_university_identity;Username=postgres;Password=***"
```

Миграции применяются автоматически при старте API или вручную:

```powershell
dotnet ef database update --project src/SmartUniversity.Identity.Api
```

## Таблицы ASP.NET Core Identity

| Таблица | Назначение |
|---|---|
| AspNetUsers | Учётные записи |
| AspNetRoles | Роли (`Teacher`, `Administrator`) |
| AspNetUserRoles | Связь пользователь–роль |
| AspNetUserClaims / AspNetRoleClaims | Claims |
| AspNetUserLogins / AspNetUserTokens | Внешние логины и токены Identity |

## TeacherProfiles

| Поле | Тип | Описание |
|---|---|---|
| Id | uuid | PK |
| UserId | text | FK → AspNetUsers, unique |
| LastName / FirstName / MiddleName | varchar | ФИО |
| ShortName | varchar | Автоматически: `Фамилия И. О.` |
| Email | varchar | Почта профиля |
| PhoneNumber | varchar | Телефон |
| University / Faculty / Department | varchar | Организация |
| Position | varchar | Должность |
| AcademicDegree / AcademicTitle | varchar | Степень / звание |
| PhotoPath | varchar | Относительный URL фото |
| CreatedAt / UpdatedAt | timestamptz | Служебные даты |

## UserSettings

| Поле | Тип | Описание |
|---|---|---|
| UserId | text | PK, FK → AspNetUsers |
| Language | varchar | `ru` / `en` |
| Theme | varchar | `Light` / `Dark` / `System` |
| NotificationsEnabled | bool | Уведомления |
| ReminderMinutesBeforeClass | int | Минуты до занятия |

## RefreshTokens

| Поле | Тип | Описание |
|---|---|---|
| Id | uuid | PK |
| UserId | text | FK → AspNetUsers |
| TokenHash | varchar(128) | SHA-256 от refresh token |
| CreatedAt / ExpiresAt | timestamptz | Срок жизни |
| IsRevoked | bool | Отозван ли токен |

При обновлении токенов выполняется ротация: старый refresh помечается `IsRevoked = true`, выдаётся новый.
