namespace Norbit.TimeTracking.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Norbit.TimeTracking.Contracts;
using Norbit.TimeTracking.Data;
using Norbit.TimeTracking.Domain;
using Norbit.TimeTracking.Services;

/// <summary>
/// Контроллер учёта задач проектов.
/// </summary>
[ApiController]
[Route("api/tasks")]
public sealed class TasksController : ControllerBase
{
    private readonly TimeTrackingDbContext _context;

    /// <summary>
    /// Инициализирует новый экземпляр контроллера.
    /// </summary>
    /// <param name="context">Контекст базы данных.</param>
    public TasksController(TimeTrackingDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Возвращает список задач с необязательными фильтрами.
    /// </summary>
    /// <param name="projectId">Фильтр по проекту.</param>
    /// <param name="isActive">Фильтр по активности.</param>
    /// <returns>Список задач.</returns>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskResponse>>> GetTasks(
        [FromQuery] int? projectId,
        [FromQuery] bool? isActive)
    {
        IQueryable<TaskItem> query = _context.Tasks.AsNoTracking();

        if (projectId.HasValue)
        {
            query = query.Where(task => task.ProjectId == projectId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(task => task.IsActive == isActive.Value);
        }

        List<TaskResponse> result = await query
            .OrderBy(task => task.Id)
            .Select(task => new TaskResponse(
                task.Id,
                task.Name,
                task.ProjectId,
                task.Project.Name,
                task.IsActive))
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>
    /// Возвращает задачу по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <returns>Задача.</returns>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskResponse>> GetTask(int id)
    {
        TaskItem? task = await _context.Tasks
            .AsNoTracking()
            .Include(item => item.Project)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (task is null)
        {
            return NotFound();
        }

        return Ok(new TaskResponse(task.Id, task.Name, task.ProjectId, task.Project.Name, task.IsActive));
    }

    /// <summary>
    /// Создаёт задачу.
    /// </summary>
    /// <param name="request">Данные задачи.</param>
    /// <returns>Созданная задача.</returns>
    [HttpPost]
    public async Task<ActionResult<TaskResponse>> CreateTask(CreateTaskRequest request)
    {
        Project? project = await _context.Projects
            .FirstOrDefaultAsync(item => item.Id == request.ProjectId);
        if (project is null)
        {
            throw new ApiException(404, "Проект не найден", $"Проект с Id={request.ProjectId} не найден.");
        }

        TaskItem task = new TaskItem
        {
            Name = request.Name.Trim(),
            ProjectId = request.ProjectId,
            IsActive = request.IsActive
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetTask),
            new { id = task.Id },
            new TaskResponse(task.Id, task.Name, task.ProjectId, project.Name, task.IsActive));
    }

    /// <summary>
    /// Полностью обновляет задачу.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="request">Новые данные задачи.</param>
    /// <returns>Обновлённая задача.</returns>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskResponse>> UpdateTask(int id, UpdateTaskRequest request)
    {
        TaskItem? task = await _context.Tasks.FirstOrDefaultAsync(item => item.Id == id);
        if (task is null)
        {
            return NotFound();
        }

        bool projectExists = await _context.Projects.AnyAsync(project => project.Id == request.ProjectId);
        if (!projectExists)
        {
            throw new ApiException(404, "Проект не найден", $"Проект с Id={request.ProjectId} не найден.");
        }

        task.Name = request.Name.Trim();
        task.ProjectId = request.ProjectId;
        task.IsActive = request.IsActive;

        await _context.SaveChangesAsync();

        string projectName = await _context.Projects
            .Where(project => project.Id == task.ProjectId)
            .Select(project => project.Name)
            .FirstAsync();

        return Ok(new TaskResponse(task.Id, task.Name, task.ProjectId, projectName, task.IsActive));
    }

    /// <summary>
    /// Удаляет задачу. Если у задачи есть проводки, возвращается 409.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <returns>Результат удаления.</returns>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        TaskItem? task = await _context.Tasks
            .Include(item => item.TimeEntries)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (task is null)
        {
            return NotFound();
        }

        if (task.TimeEntries.Count > 0)
        {
            throw new ApiException(
                409,
                "Невозможно удалить задачу",
                $"У задачи {task.Id} есть проводки времени, поэтому её нельзя удалить.");
        }

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
