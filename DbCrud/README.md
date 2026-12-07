# Задача C. CRUD-утилита (ADO.NET + Entity Framework)

Консольная утилита, реализующая операции Create/Read/Update/Delete для таблицы
`Products` базы данных `ShopAnalytics` (см. задачу B) двумя способами:

1. **ADO.NET** — `Microsoft.Data.SqlClient`, все SQL-запросы параметризованы.
2. **Entity Framework Core** — `Microsoft.EntityFrameworkCore.SqlServer`,
   контекст `ShopDbContext` с конфигурацией таблицы через `OnModelCreating`.

Обе реализации используют один интерфейс `IProductRepository`
(`GetAll`, `GetById`, `Create`, `Update`, `Delete` — асинхронные версии).

## Структура

```
DbCrud/
├── DbCrud.csproj
├── appsettings.json              # ConnectionStrings:ShopDb
├── Program.cs                    # меню и демо-сценарий
├── Abstractions/IProductRepository.cs
├── Ado/AdoProductRepository.cs
├── Ef/ShopDbContext.cs
├── Ef/EfProductRepository.cs
├── Models/Product.cs
└── README.md
```

## Настройка подключения

Строка подключения задаётся **только** в `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "ShopDb": "Server=(localdb)\\MSSQLLocalDB;Database=ShopAnalytics;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

В коде нет строк с `Server=` — подключение читается через
`ConfigurationBuilder().AddJsonFile("appsettings.json")`.

Перед запуском примените схему и данные из задачи B:

```bat
sqlcmd -S (localdb)\MSSQLLocalDB -E -i ..\Database\01_schema.sql
sqlcmd -S (localdb)\MSSQLLocalDB -E -i ..\Database\02_seed.sql
```

## Запуск

Демонстрационный сценарий (без ввода с консоли):

```bat
dotnet run --project DbCrud
```

Сценарий выполняет: «показать все» через ADO.NET и EF, добавление через
ADO.NET, обновление через EF, сравнение результата двух реализаций, удаление.

Интерактивное меню:

```bat
dotnet run --project DbCrud -- interactive
```

## Что проверять

- Все SQL-запросы параметризованы (`@Sku`, `@Name`, `@Price`, …), конкатенации нет.
- CRUD даёт одинаковый результат в обеих реализациях на одних данных.
- При отсутствии БД утилита не падает: печатает понятную ошибку и подсказку
  применить `Database/01_schema.sql` + `02_seed.sql`, код возврата ≠ 0.

## Используемые пакеты

- `Microsoft.Data.SqlClient` 5.2.2
- `Microsoft.EntityFrameworkCore.SqlServer` 9.0.0
- `Microsoft.Extensions.Configuration.Json` 9.0.0

## Локальный SQL Server без установки службы

Проверено на **SQL Server Express LocalDB** — это отдельный «лёгкий» режим SQL Server:
служба не создаётся, порт не открывается, сервер поднимается по требованию при подключении.
Строка подключения в `appsettings.json` уже указывает на `(localdb)\MSSQLLocalDB`.

Порядок проверки:

1. Применить схему и данные из `Database\README.md` (через SSMS или клиент).
2. `dotnet run --project DbCrud` — демонстрационный сценарий.
3. `dotnet run --project DbCrud -- interactive` — меню с ручным вводом.

Если `sqlcmd` не установлен, применить скрипты можно в SSMS (File → Open → File → Execute)
или любым клиентом, поддерживающим SQL Server.