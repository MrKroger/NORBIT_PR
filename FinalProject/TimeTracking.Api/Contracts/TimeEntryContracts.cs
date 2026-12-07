namespace Norbit.TimeTracking.Contracts;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Запрос на создание проводки времени.
/// </summary>
public sealed class CreateTimeEntryRequest
{
    /// <summary>
    /// Получает или задаёт дату проводки.
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Получает или задаёт количество часов.
    /// </summary>
    public decimal Hours { get; set; }

    /// <summary>
    /// Получает или задаёт описание проводки.
    /// </summary>
    [StringLength(200)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт идентификатор задачи.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int TaskId { get; set; }
}

/// <summary>
/// Запрос на полное обновление проводки времени.
/// </summary>
public sealed class UpdateTimeEntryRequest
{
    /// <summary>
    /// Получает или задаёт дату проводки.
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Получает или задаёт количество часов.
    /// </summary>
    public decimal Hours { get; set; }

    /// <summary>
    /// Получает или задаёт описание проводки.
    /// </summary>
    [StringLength(200)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт идентификатор задачи.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int TaskId { get; set; }
}

/// <summary>
/// Ответ с данными проводки времени.
/// </summary>
/// <param name="Id">Идентификатор проводки.</param>
/// <param name="Date">Дата проводки.</param>
/// <param name="Hours">Количество часов.</param>
/// <param name="Description">Описание проводки.</param>
/// <param name="TaskId">Идентификатор задачи.</param>
/// <param name="TaskName">Название задачи.</param>
public sealed record TimeEntryResponse(
    int Id,
    DateOnly Date,
    decimal Hours,
    string Description,
    int TaskId,
    string TaskName);


/// <summary>
/// Сводка по выбранному дню для визуализации «стикера».
/// </summary>
/// <param name="Date">Дата.</param>
/// <param name="TotalHours">Суммарное количество часов.</param>
/// <param name="Status">Статус: insufficient, normal или excess.</param>
/// <param name="Color">Цвет стикера: yellow, green или red.</param>
public sealed record DaySummaryResponse(
    DateOnly Date,
    decimal TotalHours,
    string Status,
    string Color);
