# Science API

Базовый адрес разработки: `http://localhost:5083`. Swagger: `/swagger`. Проверка без токена: `GET /health`. Остальные маршруты требуют Bearer JWT. Ошибки — ProblemDetails. Конфликт дубля (`409`) кладёт найденную карточку в расширение `match`.

`TeacherId` читается из токена. Чужой список по идентификатору публикации возвращает `404`.

| Метод | Маршрут | Назначение |
|---|---|---|
| GET | `/health` | Живость, без токена |
| GET | `/api/publications` | Личный список: поиск, год, вид, язык, источник, DOI, EDN, индекс, цитирования, страница |
| GET | `/api/publications/{id}` | Карточка и библиографическая строка |
| POST | `/api/publications` | Создать. `201`, либо `409`, если дубль не подтверждён |
| POST | `/api/publications/preview` | Проверка дубля без записи |
| PUT | `/api/publications/{id}` | Полная замена переданных полей. `null` очищает поле. Общую запись правит единственный владелец или администратор |
| PUT | `/api/publications/{id}/personal` | Комментарий, избранное, включение в отчёты |
| DELETE | `/api/publications/{id}` | Убрать только из своего списка |
| POST | `/api/publications/{id}/archive` | Архив, если запись можно править |
| POST | `/api/publications/{id}/link` | Добавить уже существующую запись в свой список |
| GET | `/api/publications/types` | Виды |
| POST | `/api/publications/types` | Новый вид, только администратор |
| GET | `/api/publications/{id}/authors` | Авторы |
| GET | `/api/publications/{id}/sources` | Источники |
| GET | `/api/publications/{id}/citations` | История цитирований |
| GET | `/api/publications/{id}/history` | История правок |
| POST | `/api/publications/import` | JSON-пакет, до 500 записей |
| GET | `/api/publications/import/history` | Прошлые пакеты текущего преподавателя |
| GET | `/api/publications/duplicates` | Пары на проверке |
| POST | `/api/publications/duplicates/resolve` | `link`, `dismiss` или `merge` |
| GET | `/api/science/statistics` | Сводка. Параметры `yearFrom`, `yearTo`, `source` |
| GET | `/api/science/statistics/years` | Число работ по годам |
| GET | `/api/science/statistics/types` | Число работ по видам |
| GET | `/api/science/metrics` | Локальный Хирш и введённые официальные показатели |
| POST | `/api/science/metrics` | Сохранить официальный показатель. Пустой набор чисел отклоняется |
| POST | `/api/reports/bibliography/docx` | DOCX |
| POST | `/api/reports/bibliography/xlsx` | XLSX |
| POST | `/api/reports/bibliography/pdf` | PDF |
| POST | `/api/reports/annual` | Годовой отчёт. Поле `format`: `docx`, `xlsx` или `pdf` |

`POST /api/publications` с `linkExistingId` связывает указанную запись вместо создания новой. `confirmPossibleDuplicate` разрешает сохранить только возможное совпадение по названию. Точный DOI или EDN этим флагом не обходится.

Слияние двух библиографических записей (`merge`) доступно администратору. Преподаватель может связать входящую работу со своим списком или отклонить пару.
