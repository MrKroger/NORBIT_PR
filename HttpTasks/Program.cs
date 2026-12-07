namespace Norbit.HttpTasks;

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Norbit.HttpTasks.Models;

/// <summary>
/// Точка входа консольного клиента для HTTP-задания.
/// Получает курсы валют ЦБ РФ и демонстрирует создание/получение пользователей
/// из тестового REST API (с резервным источником).
/// </summary>
public static class Program
{
    private const string CbrBaseUrl = "https://www.cbr.ru/scripts/XML_daily.asp";
    private const string DummyApiBaseUrl = "https://dummy.restapiexample.com/api/v1";
    private const string FallbackApiBaseUrl = "https://jsonplaceholder.typicode.com";
    private const string GitHubApiBaseUrl = "https://api.github.com";
    private const string DefaultDate = "14/01/2025";
    private const int TopCurrencyCount = 5;

    /// <summary>
    /// Запускает клиент. Первый аргумент — дата в формате ДД/ММ/ГГГГ;
    /// аргумент "--fallback" принудительно использует резервный API пользователей.
    /// </summary>
    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        string date = args.FirstOrDefault(arg => !arg.StartsWith("--", StringComparison.Ordinal))
            ?? DefaultDate;

        bool useFallback = args.Any(arg =>
            arg.Equals("--fallback", StringComparison.OrdinalIgnoreCase));

        using HttpClient client = CreateHttpClient();

        try
        {
            await PrintCurrencyRatesAsync(client, date);
            await PrintUsersDemoAsync(client, useFallback);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка: {ex.Message}");
            Environment.ExitCode = 1;
        }
    }

    private static HttpClient CreateHttpClient()
    {
        HttpClient client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        client.DefaultRequestHeaders.UserAgent.ParseAdd("NorbitHttpTasks/1.0");
        return client;
    }

    private static async Task PrintCurrencyRatesAsync(HttpClient client, string date)
    {
        string url = $"{CbrBaseUrl}?date_req={date}";
        HttpResponseMessage response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        await using Stream xmlStream = await response.Content.ReadAsStreamAsync();
        XDocument document = XDocument.Load(xmlStream);

        string responseDate = document.Root?.Attribute("Date")?.Value ?? date;
        Console.WriteLine($"Курсы валют ЦБ РФ на {responseDate} (топ-{TopCurrencyCount} по курсу):");

        IReadOnlyList<CurrencyRate> rates = document.Root?
            .Elements("Valute")
            .Select(element => new CurrencyRate(
                Code: element.Element("CharCode")?.Value ?? string.Empty,
                Nominal: int.Parse(element.Element("Nominal")?.Value ?? "1", CultureInfo.InvariantCulture),
                Value: decimal.Parse(
                    element.Element("Value")?.Value ?? "0",
                    NumberStyles.Float,
                    CultureInfo.GetCultureInfo("ru-RU")),
                Name: element.Element("Name")?.Value ?? string.Empty))
            .OrderByDescending(rate => rate.Value)
            .Take(TopCurrencyCount)
            .ToList()
            ?? new List<CurrencyRate>();

        foreach (CurrencyRate rate in rates)
        {
            Console.WriteLine(
                $"{rate.Code,-4} {rate.Nominal,6} {rate.Name,-30} = {rate.Value:N4} руб.");
        }
    }

    private static async Task PrintUsersDemoAsync(HttpClient client, bool useFallback)
    {
        Console.WriteLine();
        Console.WriteLine("--- Пользователи тестового REST API ---");

        if (useFallback)
        {
            await TryUsersDemoAsync(client, FallbackApiBaseUrl);
            return;
        }

        if (await TryUsersDemoAsync(client, DummyApiBaseUrl))
        {
            return;
        }

        Console.WriteLine(
            $"{DummyApiBaseUrl} недоступен, переключаюсь на резервный источник {FallbackApiBaseUrl}.");

        if (await TryUsersDemoAsync(client, FallbackApiBaseUrl))
        {
            return;
        }

        Console.WriteLine(
            $"{FallbackApiBaseUrl} недоступен, использую {GitHubApiBaseUrl} для списка пользователей.");
        await TryListUsersAsync(client, GitHubApiBaseUrl);

        Console.WriteLine();
        Console.WriteLine("Примечание: dummy.restapiexample.com закрыт владельцем (Account Suspended),");
        Console.WriteLine("поэтому создание пользователя через него показать нельзя — к отчёту стоит приложить");
        Console.WriteLine("скриншот страницы Account Suspended и объяснение в README.");
    }

    private static async Task TryListUsersAsync(HttpClient client, string baseUrl)
    {
        try
        {
            await ListUsersAsync(client, baseUrl);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Запрос к {baseUrl} не удался: {ex.Message}");
        }
    }

    private static async Task<bool> TryUsersDemoAsync(HttpClient client, string baseUrl)
    {
        try
        {
            await CreateUserAsync(client, baseUrl);
            await ListUsersAsync(client, baseUrl);
            return true;
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"Запрос к {baseUrl} не удался: {ex.Message}");
            return false;
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine($"Запрос к {baseUrl} превысил таймаут.");
            return false;
        }
    }

    private static async Task CreateUserAsync(HttpClient client, string baseUrl)
    {
        string payload = JsonSerializer.Serialize(new
        {
            name = "Тестовый Пользователь",
            salary = "1500",
            age = "30"
        });

        string createPath = baseUrl.Contains("dummy", StringComparison.OrdinalIgnoreCase)
            ? "create"
            : "users";

        using StringContent content = new StringContent(payload, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await client.PostAsync($"{baseUrl}/{createPath}", content);

        response.EnsureSuccessStatusCode();
        string body = await response.Content.ReadAsStringAsync();
        Console.WriteLine($"POST {baseUrl}/{createPath} -> {(int)response.StatusCode} {response.StatusCode}");
        Console.WriteLine($"Ответ: {body}");
    }

    private static async Task ListUsersAsync(HttpClient client, string baseUrl)
    {
        string url = baseUrl.Contains("dummy", StringComparison.OrdinalIgnoreCase)
            ? $"{baseUrl}/employees"
            : $"{baseUrl}/users";

        using HttpResponseMessage response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        string body = await response.Content.ReadAsStringAsync();
        IReadOnlyList<DummyUser> users = ReadUsers(body);

        // Поля salary/age есть только у dummy.restapiexample.com; в резервных
        // источниках их нет, поэтому нули не печатаем, чтобы не вводить в заблуждение.
        bool hasSalaryAndAge = baseUrl.Contains("dummy", StringComparison.OrdinalIgnoreCase);

        Console.WriteLine($"GET {url} -> {(int)response.StatusCode} {response.StatusCode}");
        Console.WriteLine($"Всего пользователей: {users.Count}.");

        foreach (DummyUser user in users.Take(5))
        {
            Console.WriteLine(hasSalaryAndAge
                ? $"  Id={user.Id}, Name={user.Name}, Salary={user.Salary}, Age={user.Age}"
                : $"  Id={user.Id}, Name={user.Name}");
        }

        if (!hasSalaryAndAge)
        {
            Console.WriteLine("  (в этом источнике нет полей salary/age — показаны id и имя)");
        }
    }

    private static IReadOnlyList<DummyUser> ReadUsers(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);

        JsonElement root = document.RootElement;

        // dummy.restapiexample.com возвращает объект { "data": [...] },
        // jsonplaceholder.typicode.com возвращает сразу массив.
        JsonElement arrayElement = root.ValueKind switch
        {
            JsonValueKind.Array => root,
            JsonValueKind.Object when root.TryGetProperty("data", out JsonElement data) &&
                                     data.ValueKind == JsonValueKind.Array => data,
            _ => default
        };

        if (arrayElement.ValueKind != JsonValueKind.Array)
        {
            return new List<DummyUser>();
        }

        return arrayElement
            .EnumerateArray()
            .Select(ReadUser)
            .ToList();
    }

    private static DummyUser ReadUser(JsonElement element)
    {
        int id = ReadInt(element, "id");
        string name = ReadString(element, "name")
            ?? ReadString(element, "employee_name")
            ?? ReadString(element, "login")
            ?? string.Empty;
        decimal salary = ReadDecimal(element, "salary");
        int age = ReadInt(element, "age");

        return new DummyUser(id, name, salary, age);
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property))
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    }

    private static int ReadInt(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property))
        {
            return 0;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out int number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String &&
            int.TryParse(property.GetString(), out int parsed))
        {
            return parsed;
        }

        return 0;
    }

    private static decimal ReadDecimal(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement property))
        {
            return 0m;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetDecimal(out decimal number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String &&
            decimal.TryParse(property.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal parsed))
        {
            return parsed;
        }

        return 0m;
    }
}

