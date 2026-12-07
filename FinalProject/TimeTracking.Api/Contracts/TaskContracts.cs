namespace Norbit.TimeTracking.Contracts;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Запрос на создание задачи.
/// </summary>
public sealed class CreateTaskRequest
{
    /// <summary>
    /// Получает или задаёт название задачи.
    /// </summary>
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт идентификатор проекта.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int ProjectId { get; set; }

    /// <summary>
    /// Получает или задаёт признак активности задачи.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Запрос на полное обновление задачи.
/// </summary>
public sealed class UpdateTaskRequest
{
    /// <summary>
    /// Получает или задаёт название задачи.
    /// </summary>
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт идентификатор проекта.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int ProjectId { get; set; }

    /// <summary>
    /// Получает или задаёт признак активности задачи.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Ответ с данными задачи.
/// </summary>
/// <param name="Id">Идентификатор задачи.</param>
/// <param name="Name">Название задачи.</param>
/// <param name="ProjectId">Идентификатор проекта.</param>
/// <param name="ProjectName">Название проекта.</param>
/// <param name="IsActive">Признак активности.</param>
public sealed record TaskResponse(int Id, string Name, int ProjectId, string ProjectName, bool IsActive);
