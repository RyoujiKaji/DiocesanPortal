# Diocesan Portal - User Service

Микросервис пользователей на ASP.NET Core + Entity Framework Core + Npgsql (PostgreSQL).

## Стек

- ASP.NET Core 10.0
- Entity Framework Core 10 (TPT наследование: `BaseUser` → `ParticipantUser` / `VolunteerUser` / `StaffUser`)
- Npgsql.EntityFrameworkCore.PostgreSQL (PostgreSQL)
- EFCore.NamingConventions (snake_case)
- Isopoh.Cryptography.Argon2 (хэширование паролей Argon2id)

## Структура папок (UserService)

```
Data/
  DbContext.cs          # AppDbContext с TPT-конфигурацией
  Models/               # Сущности: BaseUser, BaseMemberUser, ParticipantUser, VolunteerUser, StaffUser, RefreshSession
  Migrations/           # EF Core миграции (InitialCreate)
Repositories/           # Репозитории и Unit of Work
  IUserRepository.cs / UserRepository.cs
  IRefreshSessionRepository.cs / RefreshSessionRepository.cs
  IUnitOfWork.cs / EfUnitOfWork.cs
Services/               # Сервисы: хэширование паролей, сидер
  IPasswordHasher.cs / Argon2PasswordHasher.cs
  IUserSeeder.cs / UserSeeder.cs
Program.cs              # Регистрация DI, миграции и сидирование при старте
appsettings.json        # Строка подключения
appsettings.Development.json  # Дефолтные пароли сидера (только для разработки!)
.env.example            # Пример файла окружения (не коммитить!)
```

## Локальный запуск

### 1. Переменные окружения

Пароли для тестовых учётных записей задаются через переменные окружения или конфигурацию:

| Переменная окружения | Ключ конфигурации | Описание |
|---|---|---|
| `SEED_PARTICIPANT_PASSWORD` | `Seed:Users:ParticipantPassword` | Пароль участника |
| `SEED_VOLUNTEER_PASSWORD` | `Seed:Users:VolunteerPassword` | Пароль волонтёра |
| `SEED_STAFF_PASSWORD` | `Seed:Users:StaffPassword` | Пароль сотрудника |

Скопируйте `.env.example` в `.env` и укажите нужные значения:

```bash
cp UserService/.env.example UserService/.env
# отредактируйте .env, установив реальные пароли
```

Файл `.env` добавлен в `.gitignore` — не коммитьте его с реальными паролями.

### 2. Дефолтные пароли (только разработка)

В `UserService/appsettings.Development.json` указаны дефолтные пароли, которые используются, если переменные окружения не заданы. Этот файл предназначен только для локальной разработки.

### 3. Запуск

```bash
dotnet run --project UserService/UserService.csproj
```

При старте автоматически:
1. Применяются миграции EF Core (`Database.MigrateAsync()`)
2. Выполняется сидирование тестовых пользователей (`UserSeeder.SeedAsync()`) — идемпотентно, повторный запуск не создаёт дубли

### 4. Тестовые учётные записи

| Email | Роль | Пароль (по умолчанию) | |
|---|---|---|---|
| participant@example.com | Участник | `SEED_PARTICIPANT_PASSWORD` | — |
| volunteer@example.com | Волонтёр | `SEED_VOLUNTEER_PASSWORD` | dobro_ru_id: `1234567` |
| staff@example.com | Сотрудник | `SEED_STAFF_PASSWORD` | vk_id: `olga_staff` |

Все email нормализуются в нижний регистр при сохранении.

### 5. Миграции

Генерация начальной миграции (без подключения к БД):

```bash
dotnet ef migrations add InitialCreate --project UserService/UserService.csproj
```

Применение миграций происходит автоматически при старте приложения.

## Безопасность

- Пароли хэшируются алгоритмом Argon2id (PHC-формат, соль внутри `password_hash`).
- Отдельной колонки `password_salt` в БД нет.
- Реальные пароли не хранятся в коде и не коммятся в Git.
