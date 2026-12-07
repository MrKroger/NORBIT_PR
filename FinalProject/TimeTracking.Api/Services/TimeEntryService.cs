namespace Norbit.TimeTracking.Services;

using Microsoft.EntityFrameworkCore;
using Norbit.TimeTracking.Contracts;
using Norbit.TimeTracking.Data;
using Norbit.TimeTracking.Domain;

/// <summary>
/// Сервис бизнес-правил для проводок рабочего времени.
/// </summary>
public sealed class TimeEntryService
{
    private const decimal MaxHoursPerDay = 24m;

    private readonly TimeTrackingDbContext _context;

    /// <summary>
    /// Инициализирует новый экземпляр сервиса.
    /// </summary>
    /// <param name="context">Контекст базы данных.</param>
    public TimeEntryService(TimeTrackingDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Создаёт проводку времени с проверкой бизнес-правил.
    /// </summary>
    /// <param name="request">Запрос на создание проводки.</param>
    /// <returns>Созданная проводка.</returns>
    public async Task<TimeEntry> CreateAsync(CreateTimeEntryRequest request)
    {
        ValidateHours(request.Hours);

        TaskItem task = await GetActiveTaskAsync(request.TaskId);

        await EnsureDayLimitAsync(request.Date, request.Hours, excludingEntryId: null);

        TimeEntry entry = new TimeEntry
        {
            Date = request.Date,
            Hours = request.Hours,
            Description = request.Description,
            TaskId = request.TaskId,
            Task = task
        };

        _context.TimeEntries.Add(entry);
        await _context.SaveChangesAsync();

        return entry;
    }

    /// <summary>
    /// Обновляет проводку времени с проверкой бизнес-правил.
    /// </summary>
    /// <param name="id">Идентификатор проводки.</param>
    /// <param name="request">Запрос на обновление проводки.</param>
    /// <returns>Обновлённая проводка.</returns>
    public async Task<TimeEntry> UpdateAsync(int id, UpdateTimeEntryRequest request)
    {
        ValidateHours(request.Hours);

        TimeEntry entry = await _context.TimeEntries
            .Include(item => item.Task)
            .FirstOrDefaultAsync(item => item.Id == id)
            ?? throw new ApiException(404, "Проводка не найдена", $"Проводка с Id={id} не найдена.");

        // Если задача стала неактивной после заведения проводки, менять
        // поле «Задача» (TaskId) запрещено; остальные поля редактировать можно.
        if (!entry.Task.IsActive && request.TaskId != entry.TaskId)
        {
            throw new ApiException(
                409,
                "Задача неактивна",
                "Нельзя изменить задачу у проводки, если задача стала неактивной.");
        }

        if (request.TaskId != entry.TaskId)
        {
            await GetActiveTaskAsync(request.TaskId);
        }

        await EnsureDayLimitAsync(request.Date, request.Hours, excludingEntryId: entry.Id);

        entry.Date = request.Date;
        entry.Hours = request.Hours;
        entry.Description = request.Description;
        entry.TaskId = request.TaskId;

        await _context.SaveChangesAsync();

        return entry;
    }

    private static void ValidateHours(decimal hours)
    {
        if (hours <= 0m || hours > MaxHoursPerDay)
        {
            throw new ApiException(
                400,
                "Недопустимое количество часов",
                $"Hours должно быть больше 0 и не более {MaxHoursPerDay}.");
        }
    }

    private async Task<TaskItem> GetActiveTaskAsync(int taskId)
    {
        TaskItem? task = await _context.Tasks
            .FirstOrDefaultAsync(item => item.Id == taskId);

        if (task is null)
        {
            throw new ApiException(404, "Задача не найдена", $"Задача с Id={taskId} не найдена.");
        }

        if (!task.IsActive)
        {
            throw new ApiException(400, "Задача неактивна", "Неактивную задачу нельзя выбрать.");
        }

        return task;
    }

    private async Task EnsureDayLimitAsync(DateOnly date, decimal hours, int? excludingEntryId)
    {
        decimal daySum = await _context.TimeEntries
            .Where(entry => entry.Date == date && entry.Id != excludingEntryId)
            .SumAsync(entry => (decimal?)entry.Hours) ?? 0m;

        if (daySum + hours > MaxHoursPerDay)
        {
            throw new ApiException(
                400,
                "Превышен дневной лимит часов",
                $"Сумма часов за {date:yyyy-MM-dd} уже {daySum}; " +
                $"добавление {hours} превышает {MaxHoursPerDay}.");
        }
    }
}
