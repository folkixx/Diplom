# Diplom — ASP.NET Core Web API

Многослойная архитектура: **Controllers** → **Services** → **Repositories** → **Entities** / **DTO**.  
PostgreSQL подключён через Entity Framework Core.

## Что нужно установить

1. **.NET 8 SDK**  
   - Скачать: https://dotnet.microsoft.com/download/dotnet/8.0  
   - Проверка: `dotnet --version`

2. **PostgreSQL**  
   - Установить сервер (например с https://www.postgresql.org/download/windows/).  
   - Убедиться, что сервер запущен и есть пользователь/пароль для подключения.

## Подключение к БД

Строка подключения в `src/Diplom.API/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=diplom;Username=postgres;Password=postgres"
}
```

Измените `Host`, `Port`, `Database`, `Username`, `Password` под вашу установку PostgreSQL.

## Запуск проекта

Выполняйте команды **в обычном терминале** (не от имени администратора), из папки решения:

```bash
cd c:\Users\folki\Desktop\diplom
dotnet restore
dotnet build
```

Создание БД и таблиц (миграции EF Core):

```bash
cd src\Diplom.API
dotnet ef migrations add InitialCreate --project ..\Diplom.Repositories\Diplom.Repositories.csproj
dotnet ef database update --project ..\Diplom.Repositories\Diplom.Repositories.csproj
```

Для миграций нужен пакет `dotnet-ef`:

```bash
dotnet tool install --global dotnet-ef
```

Запуск API:

```bash
dotnet run
```

Откройте в браузере: http://localhost:5000/swagger

## Структура решения

| Проект | Назначение |
|--------|------------|
| **Diplom.API** | Точка входа, контроллеры, регистрация DI |
| **Diplom.Entities** | Сущности БД |
| **Diplom.DTO** | Модели для API (запрос/ответ) |
| **Diplom.Repositories** | DbContext, репозитории, EF Core + Npgsql |
| **Diplom.Services** | Бизнес-логика, использование репозиториев и DTO |

Пример сущности и CRUD: `Product` (Entities → DTO → Repository → Service → ProductsController).
