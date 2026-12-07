namespace Norbit.DbCrud;

using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Norbit.DbCrud.Abstractions;
using Norbit.DbCrud.Ado;
using Norbit.DbCrud.Ef;
using Norbit.DbCrud.Models;

/// <summary>
/// Точка входа консольной утилиты CRUD для таблицы Products.
/// Демонстрирует работу двух реализаций: ADO.NET и Entity Framework Core.
/// </summary>
public static class Program
{
    /// <summary>
    /// Запускает утилиту. Без аргументов выполняется демонстрационный сценарий;
    /// с аргументом "interactive" — интерактивное меню.
    /// </summary>
    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            string connectionString = LoadConnectionString();

            if (args.Contains("interactive", StringComparer.OrdinalIgnoreCase))
            {
                await RunInteractiveMenuAsync(connectionString);
            }
            else
            {
                await RunDemoAsync(connectionString);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Не удалось выполнить операцию.");
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine(
                "Проверьте строку подключения в appsettings.json и создайте БД: " +
                "dotnet run --project Database\\DbCheck (применит 01_schema.sql и 02_seed.sql), " +
                "либо выполните Database\\01_schema.sql и Database\\02_seed.sql в SSMS.");
            Environment.ExitCode = 1;
        }
    }

    private static string LoadConnectionString()
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        return configuration.GetConnectionString("ShopDb")
            ?? throw new InvalidOperationException(
                "В appsettings.json не найдена строка подключения ConnectionStrings:ShopDb.");
    }

    private static async Task RunDemoAsync(string connectionString)
    {
        await using ShopDbContext dbContext = CreateDbContext(connectionString);

        IProductRepository adoRepository = new AdoProductRepository(connectionString);
        IProductRepository efRepository = new EfProductRepository(dbContext);

        Console.WriteLine("=== ADO.NET: показать все ===");
        PrintProducts(await adoRepository.GetAllAsync());

        Console.WriteLine("=== EF Core: показать все ===");
        PrintProducts(await efRepository.GetAllAsync());

        Console.WriteLine("=== ADO.NET: добавить ===");
        Product created = await adoRepository.CreateAsync(new Product
        {
            Sku = "DEMO-001",
            Name = "Демонстрационный товар",
            CategoryId = 1,
            SupplierId = null,
            Price = 123.45m,
            StockQuantity = 7,
            IsActive = true
        });
        Console.WriteLine($"Создан товар Id={created.Id}, Sku={created.Sku}.");

        Console.WriteLine("=== EF Core: обновить ===");
        Product? loaded = await efRepository.GetByIdAsync(created.Id);
        if (loaded is not null)
        {
            loaded.Name = "Демонстрационный товар (обновлён)";
            loaded.Price = 999.99m;
            bool updated = await efRepository.UpdateAsync(loaded);
            Console.WriteLine($"Обновление выполнено: {updated}.");
        }

        Console.WriteLine("=== Сравнить результаты (одна и та же запись) ===");
        Product? viaAdo = await adoRepository.GetByIdAsync(created.Id);
        Product? viaEf = await efRepository.GetByIdAsync(created.Id);
        Console.WriteLine($"ADO.NET: Id={viaAdo?.Id}, Name={viaAdo?.Name}, Price={viaAdo?.Price}.");
        Console.WriteLine($"EF Core: Id={viaEf?.Id}, Name={viaEf?.Name}, Price={viaEf?.Price}.");

        Console.WriteLine("=== ADO.NET: удалить ===");
        bool deleted = await adoRepository.DeleteAsync(created.Id);
        Console.WriteLine($"Удаление выполнено: {deleted}.");

        Console.WriteLine("=== Итог: после удаления ===");
        PrintProducts(await efRepository.GetAllAsync());
    }

    private static async Task RunInteractiveMenuAsync(string connectionString)
    {
        await using ShopDbContext dbContext = CreateDbContext(connectionString);

        IProductRepository adoRepository = new AdoProductRepository(connectionString);
        IProductRepository efRepository = new EfProductRepository(dbContext);

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("1. ADO.NET: показать все");
            Console.WriteLine("2. ADO.NET: добавить");
            Console.WriteLine("3. ADO.NET: обновить");
            Console.WriteLine("4. ADO.NET: удалить");
            Console.WriteLine("5. EF: показать все");
            Console.WriteLine("6. EF: добавить");
            Console.WriteLine("7. EF: обновить");
            Console.WriteLine("8. EF: удалить");
            Console.WriteLine("9. Сравнить результаты");
            Console.WriteLine("0. Выход");
            Console.Write("Выберите пункт: ");

            string? input = Console.ReadLine();
            switch (input)
            {
                case "0":
                    return;
                case "1":
                    PrintProducts(await adoRepository.GetAllAsync());
                    break;
                case "2":
                    await CreateProductInteractivelyAsync(adoRepository);
                    break;
                case "3":
                    await UpdateProductInteractivelyAsync(adoRepository);
                    break;
                case "4":
                    await DeleteProductInteractivelyAsync(adoRepository);
                    break;
                case "5":
                    PrintProducts(await efRepository.GetAllAsync());
                    break;
                case "6":
                    await CreateProductInteractivelyAsync(efRepository);
                    break;
                case "7":
                    await UpdateProductInteractivelyAsync(efRepository);
                    break;
                case "8":
                    await DeleteProductInteractivelyAsync(efRepository);
                    break;
                case "9":
                    PrintProducts(await adoRepository.GetAllAsync());
                    PrintProducts(await efRepository.GetAllAsync());
                    break;
                default:
                    Console.WriteLine("Неизвестный пункт меню.");
                    break;
            }
        }
    }

    private static ShopDbContext CreateDbContext(string connectionString)
    {
        DbContextOptions<ShopDbContext> options = new DbContextOptionsBuilder<ShopDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ShopDbContext(options);
    }

    private static async Task CreateProductInteractivelyAsync(IProductRepository repository)
    {
        Console.Write("Sku: ");
        string sku = Console.ReadLine() ?? string.Empty;
        Console.Write("Name: ");
        string name = Console.ReadLine() ?? string.Empty;
        Console.Write("CategoryId: ");
        int categoryId = int.TryParse(Console.ReadLine(), out int parsedCategory) ? parsedCategory : 1;
        Console.Write("Price: ");
        decimal price = decimal.TryParse(Console.ReadLine(), out decimal parsedPrice) ? parsedPrice : 0m;

        Product product = await repository.CreateAsync(new Product
        {
            Sku = sku,
            Name = name,
            CategoryId = categoryId,
            SupplierId = null,
            Price = price,
            StockQuantity = 0,
            IsActive = true
        });

        Console.WriteLine($"Создан товар Id={product.Id}.");
    }

    private static async Task UpdateProductInteractivelyAsync(IProductRepository repository)
    {
        Console.Write("Id товара: ");
        if (!int.TryParse(Console.ReadLine(), out int id))
        {
            Console.WriteLine("Некорректный идентификатор.");
            return;
        }

        Product? product = await repository.GetByIdAsync(id);
        if (product is null)
        {
            Console.WriteLine("Товар не найден.");
            return;
        }

        Console.Write($"Name [{product.Name}]: ");
        string name = Console.ReadLine() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(name))
        {
            product.Name = name;
        }

        Console.Write($"Price [{product.Price}]: ");
        string priceInput = Console.ReadLine() ?? string.Empty;
        if (decimal.TryParse(priceInput, out decimal price))
        {
            product.Price = price;
        }

        bool updated = await repository.UpdateAsync(product);
        Console.WriteLine($"Обновление выполнено: {updated}.");
    }

    private static async Task DeleteProductInteractivelyAsync(IProductRepository repository)
    {
        Console.Write("Id товара: ");
        if (!int.TryParse(Console.ReadLine(), out int id))
        {
            Console.WriteLine("Некорректный идентификатор.");
            return;
        }

        bool deleted = await repository.DeleteAsync(id);
        Console.WriteLine($"Удаление выполнено: {deleted}.");
    }

    private static void PrintProducts(IReadOnlyList<Product> products)
    {
        Console.WriteLine(new string('-', 100));
        Console.WriteLine(
            $"{"Id",-5} {"Sku",-14} {"Name",-32} {"Cat",-4} {"Price",10} {"Stock",7} {"Active",-7}");
        Console.WriteLine(new string('-', 100));

        foreach (Product product in products)
        {
            Console.WriteLine(
                $"{product.Id,-5} {product.Sku,-14} {product.Name,-32} {product.CategoryId,-4} " +
                $"{product.Price,10:N2} {product.StockQuantity,7} {product.IsActive,-7}");
        }

        Console.WriteLine($"Всего товаров: {products.Count}.");
    }
}

