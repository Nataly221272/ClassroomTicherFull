# Identity API

Базовый URL разработки: `http://localhost:5080`  
Swagger UI: `http://localhost:5080/swagger`

Ошибки возвращаются в формате **ProblemDetails** (`application/problem+json`).

## Auth

### POST `/api/auth/register`

Регистрация преподавателя. Роль `Teacher` назначается автоматически.

Тело:

```json
{
  "userName": "ivanov",
  "email": "ivanov@university.local",
  "password": "Secret1",
  "confirmPassword": "Secret1",
  "lastName": "Иванов",
  "firstName": "Иван",
  "middleName": "Иванович"
}
```

Ответы: `201` + `AuthResponse`, `400` валидация, `409` логин/email заняты.

### POST `/api/auth/login`

Вход по логину или email.

```json
{ "login": "ivanov", "password": "Secret1" }
```

Ответы: `200`, `401`, `423` (lockout).

### POST `/api/auth/refresh`

```json
{ "accessToken": "...", "refreshToken": "..." }
```

Ротация refresh token. Ответы: `200`, `401`.

### POST `/api/auth/logout` (Bearer)

```json
{ "refreshToken": "..." }
```

Ответ: `204`.

### POST `/api/auth/change-password` (Bearer)

```json
{
  "currentPassword": "Secret1",
  "newPassword": "Secret2",
  "confirmNewPassword": "Secret2"
}
```

Ответ: `204` / `400`.

## Profile (Bearer)

| Метод | Маршрут | Описание |
|---|---|---|
| GET | `/api/profile` | Текущий профиль |
| PUT | `/api/profile` | Обновление полей профиля |
| POST | `/api/profile/photo` | `multipart/form-data` поле `file` (jpeg/png/webp, ≤ 2 МБ) |
| DELETE | `/api/profile/photo` | Удаление фото |

Пользователь всегда работает только со своим профилем (user id из JWT).

## Settings (Bearer)

| Метод | Маршрут | Описание |
|---|---|---|
| GET | `/api/settings` | Получить настройки |
| PUT | `/api/settings` | Сохранить (`Language`, `Theme`, `NotificationsEnabled`, `ReminderMinutesBeforeClass`) |

## Health

### GET `/health`

Проверка работоспособности сервиса.

## AuthResponse

```json
{
  "accessToken": "...",
  "refreshToken": "...",
  "accessTokenExpiresAt": "2026-12-15T12:00:00+00:00",
  "refreshTokenExpiresAt": "2026-12-29T11:30:00+00:00",
  "userId": "...",
  "userName": "ivanov",
  "role": "Teacher"
}
```

## JWT claims

- `sub` / `nameid` — стабильный идентификатор пользователя
- `role` / `http://schemas.microsoft.com/ws/2008/06/identity/claims/role` — роль
- Подпись: **RS256** (асимметричная)
