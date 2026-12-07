namespace Norbit.TimeTracking.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Norbit.TimeTracking.Contracts;
using Norbit.TimeTracking.Data;
using Norbit.TimeTracking.Domain;
using Norbit.TimeTracking.Services;

/// <summary>
/// Контроллер учёта проектов компании.
/// </summary>
[ApiController]
[Route("api/projects")]
public sealed class ProjectsController : ControllerBase
{
    private readonly TimeTrackingDbContext _context;

    /// <summary>
    /// Инициализирует новый экземпляр контроллера.
    /// </summary>
    /// <param name="context">Контекст базы данных.</param>
    public ProjectsController(TimeTrackingDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Возвращает список проектов с необязательными фильтрами.
    /// </summary>
    /// <param name="isActive">Фильтр по активности.</param>
    /// <param name="search">Поиск по названию или коду.</param>
    /// <returns>Список проектов.</returns>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetProjects(
        [FromQuery] bool? isActive,
        [FromQuery] string? search)
    {
        IQueryable<Project> query = _context.Projects.AsNoTracking();

        if (isActive.HasValue)
        {
            query = query.Where(project => project.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(project =>
                project.Name.Contains(term) || project.Code.Contains(term));
        }

        List<ProjectResponse> result = await query
            .OrderBy(project => project.Id)
            .Select(project => new ProjectResponse(
                project.Id,
                project.Name,
                project.Code,
                project.IsActive))
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>
    /// Возвращает проект по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор проекта.</param>
    /// <returns>Проект.</returns>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjectResponse>> GetProject(int id)
    {
        Project? project = await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        return Ok(new ProjectResponse(project.Id, project.Name, project.Code, project.IsActive));
    }

    /// <summary>
    /// Создаёт проект.
    /// </summary>
    /// <param name="request">Данные проекта.</param>
    /// <returns>Созданный проект.</returns>
    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> CreateProject(CreateProjectRequest request)
    {
        string name = request.Name.Trim();
        string code = request.Code.Trim();

        await EnsureUniqueAsync(name, code, excludeId: null);

        Project project = new Project
        {
            Name = name,
            Code = code,
            IsActive = request.IsActive
        };

        _context.Projects.Add(project);
        await SaveChangesOrConflictAsync();

        return CreatedAtAction(
            nameof(GetProject),
            new { id = project.Id },
            new ProjectResponse(project.Id, project.Name, project.Code, project.IsActive));
    }

    /// <summary>
    /// Полностью обновляет проект.
    /// </summary>
    /// <param name="id">Идентификатор проекта.</param>
    /// <param name="request">Новые данные проекта.</param>
    /// <returns>Обновлённый проект.</returns>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProjectResponse>> UpdateProject(int id, UpdateProjectRequest request)
    {
        Project? project = await _context.Projects.FirstOrDefaultAsync(item => item.Id == id);
        if (project is null)
        {
            return NotFound();
        }

        string name = request.Name.Trim();
        string code = request.Code.Trim();

        await EnsureUniqueAsync(name, code, excludeId: project.Id);

        project.Name = name;
        project.Code = code;
        project.IsActive = request.IsActive;

        await SaveChangesOrConflictAsync();

        return Ok(new ProjectResponse(project.Id, project.Name, project.Code, project.IsActive));
    }

    /// <summary>
    /// Удаляет проект. Если у проекта есть задачи, возвращается 409.
    /// </summary>
    /// <param name="id">Идентификатор проекта.</param>
    /// <returns>Результат удаления.</returns>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProject(int id)
    {
        Project? project = await _context.Projects
            .Include(item => item.Tasks)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (project.Tasks.Count > 0)
        {
            throw new ApiException(
                409,
                "Невозможно удалить проект",
                $"У проекта {project.Id} есть задачи, поэтому его нельзя удалить.");
        }

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Проверяет уникальность названия и кода проекта.
    /// </summary>
    /// <param name="name">Название проекта.</param>
    /// <param name="code">Код проекта.</param>
    /// <param name="excludeId">Идентификатор проекта, который нужно исключить из проверки.</param>
    /// <exception cref="ApiException">Выбрасывается с кодом 409, если название или код уже заняты.</exception>
    private async Task EnsureUniqueAsync(string name, string code, int? excludeId)
    {
        bool codeExists = await _context.Projects
            .AnyAsync(project => project.Code == code && project.Id != excludeId);
        if (codeExists)
        {
            throw new ApiException(
                409,
                "Код проекта уже используется",
                $"Проект с кодом '{code}' уже существует.");
        }

        bool nameExists = await _context.Projects
            .AnyAsync(project => project.Name == name && project.Id != excludeId);
        if (nameExists)
        {
            throw new ApiException(
                409,
                "Название проекта уже используется",
                $"Проект с названием '{name}' уже существует.");
        }
    }

    /// <summary>
    /// Сохраняет изменения и превращает нарушение уникальности в 409,
    /// если проверка перед сохранением была обойдена конкурентным запросом.
    /// </summary>
    /// <exception cref="ApiException">Выбрасывается с кодом 409 при нарушении уникальности.</exception>
    private async Task SaveChangesOrConflictAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            throw new ApiException(
                409,
                "Нарушено ограничение уникальности",
                "Название или код проекта должны быть уникальными. " + exception.InnerException?.Message);
        }
    }
}
