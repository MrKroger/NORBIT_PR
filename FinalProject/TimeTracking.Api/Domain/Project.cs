namespace Norbit.TimeTracking.Domain;

/// <summary>
/// Проект компании.
/// </summary>
public sealed class Project
{
    /// <summary>
    /// Получает или задаёт уникальный идентификатор проекта.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Получает или задаёт название проекта.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт код проекта.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт признак активности проекта.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Получает задачи проекта.
    /// </summary>
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
