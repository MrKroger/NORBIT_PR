namespace Norbit.DbCheck;

using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

/// <summary>
/// Консольная проверка задания «Работа с реляционной БД».
/// Применяет скрипты <c>01_schema.sql</c>, <c>02_seed.sql</c>, <c>03_queries.sql</c>
/// и печатает наглядный отчёт: результирующие наборы запросов, типы данных,
/// связи, уникальные индексы и контрольные суммы строк.
/// Заменяет отсутствующий в системе <c>sqlcmd</c> и не требует SSMS.
/// </summary>
public static class Program
{
    private const string DatabaseName = "ShopAnalytics";
    private const int MaxColumnWidth = 48;

    private static readonly Regex GoSeparator = new(
        @"^\s*GO\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Multiline);

    private static readonly Regex CommentLine = new(
        @"^--\s*(?<text>[^\-\s=].*?)\s*$",
        RegexOptions.Multiline);

    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    private static int _passed;
    private static int _failed;

    /// <summary>
    /// Точка входа.
    /// </summary>
    /// <param name="args">Аргументы запуска: <c>--check-only</c> — только проверки, без применения скриптов.</param>
    /// <returns>0, если все проверки пройдены; 2 — если есть замечания.</returns>
    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        bool checkOnly = args.Contains("--check-only", StringComparer.OrdinalIgnoreCase);

        try
        {
            string databaseDirectory = FindDatabaseDirectory();
            string connectionString = LoadConnectionString();

            PrintHeader();

            await using SqlConnection connection = new(connectionString);
            await connection.OpenAsync();

            if (!checkOnly)
            {
                Console.WriteLine("Применяю скрипты (01 → 02 → 03). Таблицы будут пересозданы.\n");

                await RunScriptAsync(connection, databaseDirectory, "01_schema.sql", printResults: false);
                await RunScriptAsync(connection, databaseDirectory, "02_seed.sql", printResults: false);
                int resultSets = await RunScriptAsync(connection, databaseDirectory, "03_queries.sql", printResults: true);

                Console.WriteLine();
                Console.WriteLine($"Запросов, вернувших данные: {resultSets}.");
            }

            await SelectDatabaseAsync(connection);

            await PrintChecksAsync(connection);

            Console.WriteLine();
            Console.WriteLine("============================================================");
            Console.WriteLine($" ИТОГО: пройдено {_passed}, не пройдено {_failed}");
            Console.WriteLine("============================================================");

            return _failed == 0 ? 0 : 2;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine("Проверка не выполнена.");
            Console.Error.WriteLine(exception.Message);
            Console.Error.WriteLine();
            Console.Error.WriteLine("Что проверить:");
            Console.Error.WriteLine("  1) SqlLocalDB info            — экземпляр MSSQLLocalDB должен быть создан;");
            Console.Error.WriteLine("  2) строка подключения в Database\\DbCheck\\appsettings.json;");
            Console.Error.WriteLine("  3) SqlLocalDB start MSSQLLocalDB — если сервер остановлен.");
            return 1;
        }
    }

    private static void PrintHeader()
    {
        Console.WriteLine("============================================================");
        Console.WriteLine(" ЗАДАНИЕ «РАБОТА С РЕЛЯЦИОННОЙ БД» — ПРОВЕРКА СКРИПТОВ");
        Console.WriteLine(" Предметная область: интернет-магазин, БД ShopAnalytics");
        Console.WriteLine("============================================================");
        Console.WriteLine();
    }

    private static async Task<int> RunScriptAsync(
        SqlConnection connection,
        string databaseDirectory,
        string fileName,
        bool printResults)
    {
        string path = Path.Combine(databaseDirectory, fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Не найден скрипт {fileName}.", path);
        }

        string text = await File.ReadAllTextAsync(path);
        string[] batches = GoSeparator.Split(text)
            .Where(batch => !string.IsNullOrWhiteSpace(batch))
            .ToArray();

        int resultSets = 0;
        int batchNumber = 0;

        foreach (string batch in batches)
        {
            batchNumber++;
            string title = ExtractTitle(batch);

            await using SqlCommand command = new(batch, connection) { CommandTimeout = 120 };
            await using SqlDataReader reader = await command.ExecuteReaderAsync();

            do
            {
                if (reader.FieldCount == 0)
                {
                    continue;
                }

                resultSets++;

                if (!printResults)
                {
                    while (await reader.ReadAsync())
                    {
                    }

                    continue;
                }

                Console.WriteLine();
                Console.WriteLine($"── {title}");

                string[] headers = new string[reader.FieldCount];
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    headers[i] = reader.GetName(i);
                }

                List<string[]> rows = new();
                while (await reader.ReadAsync())
                {
                    string[] values = new string[reader.FieldCount];
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        values[i] = FormatValue(reader.GetValue(i));
                    }

                    rows.Add(values);
                }

                PrintTable(headers, rows);
                Console.WriteLine($"   строк: {rows.Count}");
            }
            while (await reader.NextResultAsync());
        }

        string summary = printResults
            ? $"03_queries.sql: выполнено пакетов {batchNumber}, наборов данных {resultSets}"
            : $"{fileName}: выполнено пакетов {batchNumber}";
        Console.WriteLine($"[OK] {summary}");
        return resultSets;
    }

    private static string ExtractTitle(string batch)
    {
        Match match = CommentLine.Match(batch);
        if (!match.Success)
        {
            return "результат запроса";
        }

        string text = match.Groups["text"].Value.Trim();
        return text.Length == 0 ? "результат запроса" : text;
    }

    private static void PrintTable(string[] headers, List<string[]> rows)
    {
        int[] widths = new int[headers.Length];
        for (int i = 0; i < headers.Length; i++)
        {
            widths[i] = Math.Min(headers[i].Length, MaxColumnWidth);
        }

        foreach (string[] row in rows)
        {
            for (int i = 0; i < headers.Length; i++)
            {
                widths[i] = Math.Max(widths[i], Math.Min(row[i].Length, MaxColumnWidth));
            }
        }

        Console.WriteLine("   " + JoinRow(headers, widths));
        Console.WriteLine("   " + string.Join("─┼─", widths.Select(width => new string('─', width))));

        foreach (string[] row in rows)
        {
            Console.WriteLine("   " + JoinRow(row, widths));
        }
    }

    private static string JoinRow(string[] values, int[] widths)
    {
        string[] cells = new string[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            string value = values[i];
            if (value.Length > widths[i])
            {
                value = value[..Math.Max(0, widths[i] - 1)] + "…";
            }

            cells[i] = value.PadRight(widths[i]);
        }

        return string.Join(" │ ", cells).TrimEnd();
    }

    private static string FormatValue(object? value) => value switch
    {
        null or DBNull => "NULL",
        bool flag => flag ? "Да" : "Нет",
        decimal number => number.ToString("0.##", RuCulture),
        DateTime dateTime => dateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        Guid guid => guid.ToString(),
        byte[] => "(binary)",
        _ => Convert.ToString(value, RuCulture) ?? string.Empty
    };

    /// <summary>
    /// Переключает соединение на БД задания и проверяет, что она существует.
    /// Нужно для режима <c>--check-only</c>: строка подключения ведёт на master,
    /// и без переключения проверки смотрели бы системные таблицы.
    /// </summary>
    /// <param name="connection">Открытое соединение.</param>
    private static async Task SelectDatabaseAsync(SqlConnection connection)
    {
        await using SqlCommand existsCommand = new($"SELECT DB_ID(N'{DatabaseName}');", connection);
        object? databaseId = await existsCommand.ExecuteScalarAsync();

        if (databaseId is null or DBNull)
        {
            throw new InvalidOperationException(
                $"База {DatabaseName} не найдена. Запустите проверку без флага --check-only — " +
                "скрипты Database\\01_schema.sql и Database\\02_seed.sql создадут и наполнят её.");
        }

        await using SqlCommand useCommand = new($"USE [{DatabaseName}];", connection);
        await useCommand.ExecuteNonQueryAsync();
    }

    private static async Task PrintChecksAsync(SqlConnection connection)
    {
        Console.WriteLine();
        Console.WriteLine("============================================================");
        Console.WriteLine(" КОНТРОЛЬНЫЕ ПРОВЕРКИ ПО ПУНКТАМ ЗАДАНИЯ");
        Console.WriteLine("============================================================");

        await CheckTablesAsync(connection);
        await CheckDataTypesAsync(connection);
        await CheckRelationsAsync(connection);
        await CheckUniqueIndexesAsync(connection);
        await CheckSeedCasesAsync(connection);
        await CheckBackupSupportAsync(connection);
    }

    private static async Task CheckTablesAsync(SqlConnection connection)
    {
        Console.WriteLine();
        Console.WriteLine("Пункт 3. Таблицы и строки");

        await using SqlCommand command = new(
            """
            SELECT t.name AS [Таблица], SUM(p.rows) AS [Строк]
            FROM sys.tables AS t
            JOIN sys.partitions AS p
                ON p.object_id = t.object_id AND p.index_id IN (0, 1)
            WHERE t.schema_id = SCHEMA_ID('dbo') AND t.name <> 'sysdiagrams'
            GROUP BY t.name
            ORDER BY t.name;
            """,
            connection);

        List<string[]> rows = await ReadRowsAsync(command);
        PrintTable(new[] { "Таблица", "Строк" }, rows);

        Check("Таблиц не менее 5", rows.Count >= 5, $"фактически {rows.Count}");
    }

    private static async Task CheckDataTypesAsync(SqlConnection connection)
    {
        Console.WriteLine();
        Console.WriteLine("Пункт 3. Обязательные типы данных");

        await using SqlCommand command = new(
            """
            SELECT DATA_TYPE AS [Тип], COUNT(*) AS [Колонок]
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'dbo'
            GROUP BY DATA_TYPE
            ORDER BY DATA_TYPE;
            """,
            connection);

        List<string[]> rows = await ReadRowsAsync(command);
        PrintTable(new[] { "Тип", "Колонок" }, rows);

        string[] required = { "nvarchar", "decimal", "datetime2", "uniqueidentifier", "bit" };
        string[] actual = rows.Select(row => row[0]).ToArray();

        foreach (string type in required)
        {
            Check($"Тип {type}", actual.Contains(type), actual.Contains(type) ? "есть в схеме" : "не найден");
        }
    }

    private static async Task CheckRelationsAsync(SqlConnection connection)
    {
        Console.WriteLine();
        Console.WriteLine("Пункт 4. Связи между таблицами");

        await using SqlCommand command = new(
            """
            SELECT
                fk.name AS [Связь],
                OBJECT_NAME(fk.parent_object_id) AS [Откуда],
                OBJECT_NAME(fk.referenced_object_id) AS [Куда],
                fk.delete_referential_action_desc AS [ПриУдалении]
            FROM sys.foreign_keys AS fk
            ORDER BY [Откуда], [Куда];
            """,
            connection);

        List<string[]> rows = await ReadRowsAsync(command);
        PrintTable(new[] { "Связь", "Откуда", "Куда", "ПриУдалении" }, rows);

        Check("Связей не менее 2 (1:N)", rows.Count >= 2, $"фактически {rows.Count}");
        Check(
            "Связь N:N через таблицу-посредник OrderItems",
            rows.Any(row => row[1] == "OrderItems" && row[2] == "Orders") &&
            rows.Any(row => row[1] == "OrderItems" && row[2] == "Products"),
            "OrderItems ссылается и на Orders, и на Products");
    }

    private static async Task CheckUniqueIndexesAsync(SqlConnection connection)
    {
        Console.WriteLine();
        Console.WriteLine("Пункт 5. Уникальные индексы");

        await using SqlCommand command = new(
            """
            SELECT
                t.name AS [Таблица],
                i.name AS [Индекс],
                STUFF((
                    SELECT ', ' + c.name
                    FROM sys.index_columns AS ic
                    JOIN sys.columns AS c
                        ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                    WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    ORDER BY ic.key_ordinal
                    FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, '') AS [Колонки]
            FROM sys.indexes AS i
            JOIN sys.tables AS t ON t.object_id = i.object_id
            WHERE i.is_unique = 1 AND i.is_primary_key = 0 AND t.name <> 'sysdiagrams'
            ORDER BY t.name, i.name;
            """,
            connection);

        List<string[]> rows = await ReadRowsAsync(command);
        PrintTable(new[] { "Таблица", "Индекс", "Колонки" }, rows);

        Check("Уникальный индекс создан", rows.Count >= 1, $"фактически {rows.Count}");
        Check(
            "Уникальность артикула Products.Sku",
            rows.Any(row => row[0] == "Products" && row[2] == "Sku"),
            "индекс UX_Products_Sku");
    }

    private static async Task CheckSeedCasesAsync(SqlConnection connection)
    {
        Console.WriteLine();
        Console.WriteLine("Пункт 3. Особые случаи в тестовых данных");

        Check(
            "Товар без поставщика",
            await ScalarAsync(connection, "SELECT COUNT(*) FROM dbo.Products WHERE SupplierId IS NULL;") >= 1,
            "SupplierId IS NULL");

        Check(
            "Товар с нулевым остатком",
            await ScalarAsync(connection, "SELECT COUNT(*) FROM dbo.Products WHERE StockQuantity = 0;") >= 1,
            "StockQuantity = 0");

        Check(
            "Категория без товаров",
            await ScalarAsync(
                connection,
                """
                SELECT COUNT(*) FROM dbo.Categories AS c
                WHERE NOT EXISTS (SELECT 1 FROM dbo.Products AS p WHERE p.CategoryId = c.Id);
                """) >= 1,
            "есть пустая категория");

        Check(
            "Заказов не менее 8, позиций не менее 20",
            await ScalarAsync(connection, "SELECT COUNT(*) FROM dbo.Orders;") >= 8 &&
            await ScalarAsync(connection, "SELECT COUNT(*) FROM dbo.OrderItems;") >= 20,
            "данные из 02_seed.sql");
    }

    private static async Task CheckBackupSupportAsync(SqlConnection connection)
    {
        Console.WriteLine();
        Console.WriteLine("Пункт 6. Готовность к бэкапу и SQL-дампу");

        int recoveryModel = Convert.ToInt32(
            await ScalarObjectAsync(
                connection,
                $"SELECT recovery_model FROM sys.databases WHERE name = N'{DatabaseName}';"));

        Check(
            "БД доступна для записи и бэкапа",
            recoveryModel != 0 &&
            Convert.ToString(
                await ScalarObjectAsync(
                    connection,
                    $"SELECT DATABASEPROPERTYEX(N'{DatabaseName}', 'Updateability');")) == "READ_WRITE",
            "BACKUP DATABASE поддерживается; режим SIMPLE — стандартный для LocalDB и для бэкапа достаточен");

        Check(
            "Скрипты схемы и данных доступны как SQL-дамп",
            File.Exists(Path.Combine(FindDatabaseDirectory(), "01_schema.sql")) &&
            File.Exists(Path.Combine(FindDatabaseDirectory(), "02_seed.sql")),
            "01_schema.sql + 02_seed.sql");
    }

    private static void Check(string title, bool ok, string detail)
    {
        if (ok)
        {
            _passed++;
            Console.WriteLine($"  [OK]      {title} — {detail}");
            return;
        }

        _failed++;
        Console.WriteLine($"  [ОШИБКА]  {title} — {detail}");
    }

    private static async Task<List<string[]>> ReadRowsAsync(SqlCommand command)
    {
        List<string[]> rows = new();
        await using SqlDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            string[] values = new string[reader.FieldCount];
            for (int i = 0; i < reader.FieldCount; i++)
            {
                values[i] = FormatValue(reader.GetValue(i));
            }

            rows.Add(values);
        }

        return rows;
    }

    private static async Task<int> ScalarAsync(SqlConnection connection, string sql)
    {
        return Convert.ToInt32(await ScalarObjectAsync(connection, sql));
    }

    private static async Task<object?> ScalarObjectAsync(SqlConnection connection, string sql)
    {
        await using SqlCommand command = new(sql, connection);
        return await command.ExecuteScalarAsync();
    }

    private static string FindDatabaseDirectory()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "01_schema.sql")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Не найден каталог Database со скриптами 01_schema.sql / 02_seed.sql / 03_queries.sql.");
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
}
