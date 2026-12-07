namespace Norbit.TimeTracking.Domain;

/// <summary>
/// Проводка (факт списания рабочего времени) по задаче.
/// </summary>
public sealed class TimeEntry
{
    /// <summary>
    /// Получает или задаёт уникальный идентификатор проводки.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Получает или задаёт дату проводки (без учёта времени).
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Получает или задаёт количество часов.
    /// </summary>
    public decimal Hours { get; set; }

    /// <summary>
    /// Получает или задаёт описание проводки.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт идентификатор задачи.
    /// </summary>
    public int TaskId { get; set; }

    /// <summary>
    /// Получает задачу проводки.
    /// </summary>
    public TaskItem Task { get; set; } = null!;
}
