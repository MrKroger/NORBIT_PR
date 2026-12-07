namespace Norbit.TimeTracking.Contracts;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Запрос на создание проекта.
/// </summary>
public sealed class CreateProjectRequest
{
    /// <summary>
    /// Получает или задаёт название проекта.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт код проекта.
    /// </summary>
    [Required]
    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт признак активности проекта.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Запрос на полное обновление проекта.
/// </summary>
public sealed class UpdateProjectRequest
{
    /// <summary>
    /// Получает или задаёт название проекта.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт код проекта.
    /// </summary>
    [Required]
    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт признак активности проекта.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Ответ с данными проекта.
/// </summary>
/// <param name="Id">Идентификатор проекта.</param>
/// <param name="Name">Название проекта.</param>
/// <param name="Code">Код проекта.</param>
/// <param name="IsActive">Признак активности.</param>
public sealed record ProjectResponse(int Id, string Name, string Code, bool IsActive);
