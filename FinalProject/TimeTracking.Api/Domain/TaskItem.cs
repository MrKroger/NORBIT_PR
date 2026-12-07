namespace Norbit.TimeTracking.Domain;

/// <summary>
/// Задача проекта.
/// </summary>
public sealed class TaskItem
{
    /// <summary>
    /// Получает или задаёт уникальный идентификатор задачи.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Получает или задаёт название задачи.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт идентификатор проекта, к которому относится задача.
    /// </summary>
    public int ProjectId { get; set; }

    /// <summary>
    /// Получает или задаёт признак активности задачи.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Получает проект задачи.
    /// </summary>
    public Project Project { get; set; } = null!;

    /// <summary>
    /// Получает проводки времени по задаче.
    /// </summary>
    public ICollection<TimeEntry> TimeEntries { get; set; } = new List<TimeEntry>();
}
