namespace Norbit.HttpTasks.Models;

/// <summary>
/// Курс валюты из ответа ЦБ РФ.
/// </summary>
/// <param name="Code">Буквенный код валюты (например, USD).</param>
/// <param name="Nominal">Номинал (количество единиц валюты).</param>
/// <param name="Value">Курс в рублях за номинал.</param>
/// <param name="Name">Наименование валюты.</param>
public sealed record CurrencyRate(
    string Code,
    int Nominal,
    decimal Value,
    string Name);
