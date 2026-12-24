# LAB_TRIS
**Тема:** Система обработки обращений жильцов общежития
**Студент:** Болтенко Мария Васильевна
**Группа:** ТРИС-2-23
**Стек:** Vue 3 + ASP.NET Core + PostgreSQL
**Курс:** Б1.В.ДЭ.01.02.02 · РИС и Web · семестр 1 · 2026/2027

---

## Структура репозитория

```text
LAB_TRIS/
├── README.md            ← этот файл (поставка)
├── .gitignore
├── docs/                ← ЛР1–2 (ТЗ, архитектура, модель, API-контракт)
│   ├── api-collection/  ← коллекция запросов ЛР8
│   ├── reports/         ← отчёты lab-03 … lab-13
│   ├── role-matrix.md   ← матрица ролей ЛР11
│   ├── acceptance-check.md, known-defects.md, predefense-check.md
│   └── kursovaya-zapiska.md
├── frontend/            ← Vue 3 + Vite (ЛР3–6, 11)
├── backend/             ← ASP.NET Core Web API (ЛР7–8, 10–11)
└── db/                  ← schema.sql, seed.sql, queries.sql (ЛР9)
```

## Стек и версии

- Node.js LTS, npm; Vue 3, vue-router, Vite (клиент, обычно порт 5173; если он занят, Vite может выбрать 5174);
- .NET 8 SDK (сервер ASP.NET Core, порт 5000), EF Core + Npgsql;
- PostgreSQL 14+ (порт 5432).

## Подготовка (один раз)

1. Установить Node.js LTS, .NET 8 SDK, PostgreSQL.
2. Создать учебную базу:

   ```bash
   createdb dorm_tickets
   ```

3. Настроить строку подключения через user-secrets (не коммитится):

   ```bash
   cd backend
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=dorm_tickets;Username=postgres;Password=ВАШ_ПАРОЛЬ"
   ```

   В `appsettings.json` настоящего пароля нет — только ключ с пустым
   значением. Безопасный шаблон настроек находится в
   `backend/appsettings.Development.json.example`; он содержит только плейсхолдер.
   Пароль PostgreSQL и ключ JWT в Git не пишем.

4. Применить миграции (создаёт таблицы и обновляет их структуру; учебные данные — в `db/seed.sql`):

   ```bash
   cd backend
   dotnet ef database update
   ```

5. Учебные данные для SQL-запросов (необязательно для работы API):

   ```bash
   psql -d dorm_tickets -f db/schema.sql   # пересоздаёт таблицы
   psql -d dorm_tickets -f db/seed.sql     # учебные данные, все 4 статуса
   ```

## Запуск

Терминал 1 — сервер:

```bash
cd backend
dotnet restore
dotnet run          # http://localhost:5000  Swagger: http://localhost:5000/swagger
```

Терминал 2 — клиент:

```bash
cd frontend
npm install
cp .env.example .env
npm run dev         # адрес будет показан Vite (5173 или следующий свободный порт)
```

В `.env`: `VITE_API_BASE_URL=http://localhost:5000` и `VITE_USE_MOCK=false`
(настоящий API; это обязательный режим для ролевого интерфейса). После изменения `.env`
перезапустите `npm run dev`. Учебный `VITE_USE_MOCK=true` оставлен для демонстрации
старого mock-сценария и не поддерживает ролевое распределение заявок.

## Учебные учётки (ЛР11)

Способ входа — один: учебный JWT в заголовке `Authorization` (`POST /api/auth/login`).

| Логин | Роль | Пароль (учебный) |
|-------|------|------------------|
| `komendant` | Комендант — создаёт обращения, видит все и может удалять | `Komendant2026!` |
| `santekhnik` | Сантехник — видит назначенные заявки, принимает и завершает | `Santekhnik2026!` |
| `elektrik` | Электрик — видит назначенные заявки, принимает и завершает | `Elektrik2026!` |

В базе пароли лежат хэшем (PBKDF2, ASP.NET Identity), это учебные учётки
только для лабораторного контура.

## Комнаты

При запуске backend автоматически проверяет и добавляет недостающие комнаты (повторный запуск не создаёт дубликаты):

- 1 этаж: `101`, `102`, `103`, `104`;
- 2 этаж: `201`, `202`, `203`, `204`;
- 3 этаж: `301`, `302`, `303`, `304`.

Первая цифра номера комнаты обозначает этаж. Комендант выбирает комнату при создании обращения.

## Возможности по ролям

- **Комендант:** создаёт обращения от жильцов, выбирает комнату и исполнителя, видит все обращения и может удалить любое обращение. Удаление требует подтверждения в интерфейсе.
- **Сантехник и электрик:** видят только назначенные им обращения; могут принять новую заявку в работу и завершить её, оставив комментарий о результате. Удаление обращений им недоступно.

## Проверочный сценарий (ЛР12)

1. Войти комендантом на адрес frontend, указанный Vite (например, `http://localhost:5174/login`).
2. Создать обращение на `/new`, выбрать комнату и исполнителя — `POST /api/tickets` → 201,
   заявка сразу назначается сотруднику и получает статус `New`.
3. Выйти и войти исполнителем (`santehnik` или `elektrik`): он увидит только свои заявки.
4. Нажать «Принять в работу», затем завершить заявку и при желании оставить комментарий о результате.
5. Снова войти комендантом: статус и комментарий выполнения отображаются в общей карточке.
6. Комендант может удалить обращение кнопкой «Удалить обращение»; перед удалением приложение запрашивает подтверждение.
7. Один и тот же `id` виден в UI, в Network и в SQL:

   ```sql
   SELECT id, number, title, status, assignee_user_id, completion_comment
   FROM tickets
   WHERE id = 1;
   ```

8. Перезапустить API — запись на месте.

Полная таблица: `docs/acceptance-check.md`; сценарий демо на 7 минут —
`docs/predefense-check.md`.

## Служебные адреса сервера (ЛР7)

- `GET /health` — только доступность процесса (liveness); создание
  обращений он **не** проверяет, настоящее создание появилось в ЛР8.
- `GET /info` — имя приложения и среда.

## Проверка API без Vue

Импортировать `docs/api-collection/tickets.postman_collection.json`
в Postman, базовый URL — переменная `baseUrl` (`http://localhost:5000`).
В коллекции: вход (200), создание (201), короткая тема (400), список (200),
несуществующий id (404), статус без исполнителя (409), роль без права (403).

## Известные ограничения

- После перезапуска **backend в ЛР7–8** список пуст — данные были в памяти.
  С ЛР10 данные хранятся в PostgreSQL.
- Генерация номера `ОБР-ГГГГ-NNN` сериализуется транзакционной advisory-блокировкой
  PostgreSQL; конкурентный сценарий следует проверить на локальном стенде.
- JWT-ключ по умолчанию используется только в Development; настоящий
  задаётся через `dotnet user-secrets set "Jwt:Key" "…"`.
- Полный список — `docs/known-defects.md`.

## Лабораторные работы и коммиты

| ЛР | Тема | Где смотреть | Коммит |
|----|------|--------------|--------|
| 1 | Анализ и требования | `docs/lab-01-requirements.md`, `docs/project-proposal.md`, `docs/requirements-matrix.md` | «ЛР1» |
| 2 | Архитектура и модель данных | `docs/architecture.md`, `docs/data-model.md`, `docs/api-contract.md` | «Лаб2» |
| 3 | Vue: каркас и экраны | `frontend/` | «ЛР3: каркас Vue и три экрана» |
| 4 | Vue: компоненты и маршруты | `frontend/src/router.js`, `pages/`, `components/` | «ЛР4: компоненты и маршруты Vue» |
| 5 | Vue: форма и список в памяти | `frontend/src/pages/TicketNew.vue`, `ticketsStore.js` | «ЛР5: форма и список в памяти» |
| 6 | Vue: клиент API | `frontend/src/api/`, отчёт `docs/reports/lab-06.md` | «ЛР6: клиент API, mock и состояния UI» |
| 7 | Каркас Web API | `backend/`, `/health`, `/info`, Swagger | «ЛР7: каркас ASP.NET Core Web API» |
| 8 | REST и валидация | `backend/Controllers/TicketsController.cs`, коллекция | «ЛР8: REST и валидация» |
| 9 | PostgreSQL и SQL | `db/` | «ЛР9: PostgreSQL и SQL» |
| 10 | EF Core и PostgreSQL | `backend/Data/`, `backend/Migrations/` | «ЛР10: EF Core и PostgreSQL» |
| 11 | Вход и доступ | `backend/Auth/`, `backend/Controllers/AuthController.cs`, `docs/role-matrix.md` | «ЛР11: вход и доступ» |
| 12 | Сквозная сборка | `docs/acceptance-check.md`, `docs/known-defects.md` | «ЛР12: сквозная сборка» |
| 13 | Предзащита | `docs/predefense-check.md`, `docs/kursovaya-zapiska.md`, `docs/reports/lab-13.md` | «ЛР13: предзащита» |
