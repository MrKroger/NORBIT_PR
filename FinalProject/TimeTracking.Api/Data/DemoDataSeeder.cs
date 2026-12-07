namespace Norbit.TimeTracking.Data;

using Microsoft.EntityFrameworkCore;
using Norbit.TimeTracking.Domain;

/// <summary>
/// Наполняет пустую базу демонстрационными данными, чтобы интерфейс и Swagger
/// сразу показывали работу правил задания: активные и неактивные проекты,
/// активные задачи, проводки с разной суммой часов за день (жёлтый, зелёный
/// и красный стикеры) и проводку по задаче, которая стала неактивной.
/// Если в базе уже есть проекты, метод ничего не меняет.
/// </summary>
public static class DemoDataSeeder
{
    private const decimal YellowDayHours = 6m;
    private const decimal GreenDayHours = 8m;
    private const decimal RedDayHours = 9m;

    /// <summary>
    /// Добавляет демонстрационные данные в пустую базу.
    /// </summary>
    /// <param name="context">Контекст базы данных.</param>
    public static void Seed(TimeTrackingDbContext context)
    {
        if (context.Projects.Any())
        {
            return;
        }

        Project crm = new() { Name = "Внедрение CRM", Code = "CRM-2026", IsActive = true };
        Project portal = new() { Name = "Корпоративный портал", Code = "PORTAL", IsActive = true };
        Project archive = new() { Name = "Архив документов", Code = "ARCHIVE", IsActive = false };

        context.Projects.AddRange(crm, portal, archive);
        context.SaveChanges();

        TaskItem design = new() { Name = "Проектирование модели данных", ProjectId = crm.Id, IsActive = true };
        TaskItem integration = new() { Name = "Интеграция с 1С", ProjectId = crm.Id, IsActive = true };
        TaskItem layout = new() { Name = "Вёрстка личного кабинета", ProjectId = portal.Id, IsActive = true };
        TaskItem migration = new() { Name = "Миграция старых документов", ProjectId = archive.Id, IsActive = false };

        context.Tasks.AddRange(design, integration, layout, migration);
        context.SaveChanges();

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly yesterday = today.AddDays(-1);
        DateOnly dayBeforeYesterday = today.AddDays(-2);
        DateOnly inactiveTaskDay = today.AddDays(-3);

        // Зелёный стикер: ровно 8 часов за день.
        context.TimeEntries.AddRange(
            new TimeEntry
            {
                Date = today,
                Hours = 4.5m,
                Description = "Схема сущностей и связей",
                TaskId = design.Id
            },
            new TimeEntry
            {
                Date = today,
                Hours = GreenDayHours - 4.5m,
                Description = "Ревью схемы с аналитиком",
                TaskId = design.Id
            },
            // Жёлтый стикер: меньше 8 часов за день.
            new TimeEntry
            {
                Date = yesterday,
                Hours = 3m,
                Description = "Настройка обмена справочниками",
                TaskId = integration.Id
            },
            new TimeEntry
            {
                Date = yesterday,
                Hours = YellowDayHours - 3m,
                Description = "Разбор ошибок обмена",
                TaskId = integration.Id
            },
            // Красный стикер: больше 8 часов за день.
            new TimeEntry
            {
                Date = dayBeforeYesterday,
                Hours = 5m,
                Description = "Вёрстка списка проводок",
                TaskId = layout.Id
            },
            new TimeEntry
            {
                Date = dayBeforeYesterday,
                Hours = RedDayHours - 5m,
                Description = "Доработка стикеров по макету",
                TaskId = layout.Id
            },
            // Проводка по задаче, которая стала неактивной: поле «Задача»
            // в интерфейсе блокируется, остальные поля редактировать можно.
            new TimeEntry
            {
                Date = inactiveTaskDay,
                Hours = 2m,
                Description = "Перенос документов из старой системы",
                TaskId = migration.Id
            });

        context.SaveChanges();
    }
}
