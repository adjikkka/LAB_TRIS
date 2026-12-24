# Модель данных

## 1. Словарь терминов

| Термин курса | Термин проекта |
| :--- | :--- |
| Ticket | Обращение |
| Site / Room | Комната |
| User | Пользователь |

В технической части используется имя сущности `Ticket`, а в интерфейсе предметной области — «Обращение».

## 2. Сущность Ticket

Обращение фиксирует бытовую неисправность и её обработку.

| Поле PostgreSQL | Тип | Назначение |
| :--- | :--- | :--- |
| id | integer, PK | Идентификатор |
| number | varchar(20), UNIQUE | Человекочитаемый номер вида `ОБР-ГГГГ-NNN` |
| title | varchar(80) | Тема обращения |
| description | varchar(500) | Описание проблемы |
| status | varchar(20), CHECK | Текущий статус |
| room_id | integer, FK | Комната |
| created_at | timestamptz, DEFAULT now() | Дата и время создания |
| created_by_user_id | integer, FK | Автор записи |
| assignee_user_id | integer, FK, NULL | Назначенный исполнитель |
| completion_comment | varchar(500), NULL | Комментарий о выполнении |

Допустимые статусы: `New` (новое), `InProgress` (в работе), `Closed` (выполнено), `Cancelled` (отменено). Набор ограничен CHECK-констрейнтом `tickets_status_check`.

## 3. Сущность Room

| Поле PostgreSQL | Тип | Назначение |
| :--- | :--- | :--- |
| id | integer, PK | Идентификатор комнаты |
| name | varchar(50) | Номер/название комнаты |

Название комнаты хранится один раз в справочнике. В обращении сохраняется только внешний ключ `room_id`.

## 4. Сущность User

| Поле PostgreSQL | Тип | Назначение |
| :--- | :--- | :--- |
| id | integer, PK | Идентификатор пользователя |
| name | varchar(100) | Отображаемое имя |
| login | varchar(50), UNIQUE | Уникальный логин |
| role | varchar(30), CHECK | Роль пользователя |
| password_hash | varchar(200) | Хэш пароля ASP.NET Identity (PBKDF2) |

Допустимые роли: `Комендант`, `Сантехник`, `Электрик`. Ограничение `users_role_check` не позволяет сохранить произвольную роль. Логин уникален на уровне БД.

## 5. Связи между сущностями

- Одна комната содержит много обращений; каждое обращение относится к одной комнате.
- Один пользователь может создать много обращений; у каждого обращения один автор.
- Один пользователь-исполнитель может быть назначен на несколько обращений.
- Исполнитель у обращения может быть не назначен (`assignee_user_id IS NULL`).
- Внешние ключи используют `ON DELETE RESTRICT`, чтобы не удалять связанные записи случайно.

## 6. Проверка 3НФ

Название комнаты и сведения о пользователе не дублируются в таблице обращений. Связи реализованы внешними ключами, а справочные атрибуты хранятся в соответствующих таблицах. Поэтому изменение названия комнаты или имени пользователя не требует обновлять каждое обращение.

## 7. ER-модель

```mermaid
erDiagram
    USER ||--o{ TICKET : "создаёт"
    USER o|--o{ TICKET : "исполняет"
    ROOM ||--o{ TICKET : "содержит"

    USER {
        int id PK
        string name
        string login UK
        string role
        string password_hash
    }

    ROOM {
        int id PK
        string name
    }

    TICKET {
        int id PK
        string number UK
        string title
        string description
        string status
        int room_id FK
        datetime created_at
        int created_by_user_id FK
        int assignee_user_id FK
        string completion_comment
    }
```

Индексы для списка обращений: `tickets_status_idx`, `tickets_created_at_idx` и составной `tickets_status_created_at_idx`. Уникальные индексы обеспечивают уникальность номера обращения и логина пользователя.
