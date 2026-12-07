namespace Norbit.TimeTracking.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Norbit.TimeTracking.Contracts;
using Norbit.TimeTracking.Data;
using Norbit.TimeTracking.Domain;
using Norbit.TimeTracking.Services;

/// <summary>
/// Контроллер учёта проводок рабочего времени.
/// </summary>
[ApiController]
[Route("api/time-entries")]
public sealed class TimeEntriesController : ControllerBase
{
    private readonly TimeTrackingDbContext _context;
    private readonly TimeEntryService _timeEntryService;

    /// <summary>
    /// Инициализирует новый экземпляр контроллера.
    /// </summary>
    /// <param name="context">Контекст базы данных.</param>
    /// <param name="timeEntryService">Сервис бизнес-правил проводок.</param>
    public TimeEntriesController(TimeTrackingDbContext context, TimeEntryService timeEntryService)
    {
        _context = context;
        _timeEntryService = timeEntryService;
    }

    /// <summary>
    /// Возвращает список проводок с фильтрами и пагинацией.
    /// </summary>
    /// <param name="date">Конкретный день (YYYY-MM-DD).</param>
    /// <param name="month">Конкретный месяц (YYYY-MM).</param>
    /// <param name="from">Начальная дата диапазона.</param>
    /// <param name="to">Конечная дата диапазона.</param>
    /// <param name="taskId">Фильтр по задаче.</param>
    /// <param name="page">Номер страницы.</param>
    /// <param name="pageSize">Размер страницы.</param>
    /// <returns>Список проводок.</returns>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TimeEntryResponse>>> GetTimeEntries(
        [FromQuery] DateOnly? date,
        [FromQuery] string? month,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? taskId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize < 1 || pageSize > 100)
        {
            pageSize = 20;
        }

        IQueryable<TimeEntry> query = _context.TimeEntries.AsNoTracking();

        if (date.HasValue)
        {
            query = query.Where(entry => entry.Date == date.Value);
        }

        if (!string.IsNullOrWhiteSpace(month) &&
            DateOnly.TryParseExact(month, "yyyy-MM", out DateOnly monthStart))
        {
            DateOnly monthEnd = monthStart.AddMonths(1).AddDays(-1);
            query = query.Where(entry => entry.Date >= monthStart && entry.Date <= monthEnd);
        }

        if (from.HasValue)
        {
            query = query.Where(entry => entry.Date >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(entry => entry.Date <= to.Value);
        }

        if (taskId.HasValue)
        {
            query = query.Where(entry => entry.TaskId == taskId.Value);
        }

        List<TimeEntryResponse> result = await query
            .OrderByDescending(entry => entry.Date)
            .ThenByDescending(entry => entry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(entry => new TimeEntryResponse(
                entry.Id,
                entry.Date,
                entry.Hours,
                entry.Description,
                entry.TaskId,
                entry.Task.Name))
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>
    /// Возвращает проводку по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор проводки.</param>
    /// <returns>Проводка.</returns>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TimeEntryResponse>> GetTimeEntry(int id)
    {
        TimeEntry? entry = await _context.TimeEntries
            .AsNoTracking()
            .Include(item => item.Task)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (entry is null)
        {
            return NotFound();
        }

        return Ok(new TimeEntryResponse(
            entry.Id,
            entry.Date,
            entry.Hours,
            entry.Description,
            entry.TaskId,
            entry.Task.Name));
    }

    /// <summary>
    /// Создаёт проводку времени.
    /// </summary>
    /// <param name="request">Данные проводки.</param>
    /// <returns>Созданная проводка.</returns>
    [HttpPost]
    public async Task<ActionResult<TimeEntryResponse>> CreateTimeEntry(CreateTimeEntryRequest request)
    {
        TimeEntry entry = await _timeEntryService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetTimeEntry),
            new { id = entry.Id },
            new TimeEntryResponse(
                entry.Id,
                entry.Date,
                entry.Hours,
                entry.Description,
                entry.TaskId,
                entry.Task.Name));
    }

    /// <summary>
    /// Полностью обновляет проводку времени.
    /// </summary>
    /// <param name="id">Идентификатор проводки.</param>
    /// <param name="request">Новые данные проводки.</param>
    /// <returns>Обновлённая проводка.</returns>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<TimeEntryResponse>> UpdateTimeEntry(int id, UpdateTimeEntryRequest request)
    {
        TimeEntry entry = await _timeEntryService.UpdateAsync(id, request);

        return Ok(new TimeEntryResponse(
            entry.Id,
            entry.Date,
            entry.Hours,
            entry.Description,
            entry.TaskId,
            entry.Task.Name));
    }

    /// <summary>
    /// Удаляет проводку времени.
    /// </summary>
    /// <param name="id">Идентификатор проводки.</param>
    /// <returns>Результат удаления.</returns>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTimeEntry(int id)
    {
        TimeEntry? entry = await _context.TimeEntries.FirstOrDefaultAsync(item => item.Id == id);
        if (entry is null)
        {
            return NotFound();
        }

        _context.TimeEntries.Remove(entry);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Возвращает сумму часов за выбранный день и цвет «стикера» визуализации.
    /// </summary>
    /// <param name="date">День (YYYY-MM-DD).</param>
    /// <returns>Сводка по дню.</returns>
    [HttpGet("daily-summary")]
    public async Task<ActionResult<DaySummaryResponse>> GetDaySummary([FromQuery] DateOnly date)
    {
        decimal totalHours = await _context.TimeEntries
            .Where(entry => entry.Date == date)
            .SumAsync(entry => (decimal?)entry.Hours) ?? 0m;

        string status = totalHours switch
        {
            < 8m => "insufficient",
            8m => "normal",
            _ => "excess"
        };

        string color = status switch
        {
            "insufficient" => "yellow",
            "normal" => "green",
            _ => "red"
        };

        return Ok(new DaySummaryResponse(date, totalHours, status, color));
    }
}

