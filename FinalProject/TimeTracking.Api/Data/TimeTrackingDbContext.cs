namespace Norbit.TimeTracking.Data;

using Microsoft.EntityFrameworkCore;
using Norbit.TimeTracking.Domain;

/// <summary>
/// Контекст базы данных учёта рабочего времени.
/// </summary>
public sealed class TimeTrackingDbContext : DbContext
{
    /// <summary>
    /// Инициализирует новый экземпляр контекста.
    /// </summary>
    /// <param name="options">Настройки контекста.</param>
    public TimeTrackingDbContext(DbContextOptions<TimeTrackingDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Получает набор проектов.
    /// </summary>
    public DbSet<Project> Projects => Set<Project>();

    /// <summary>
    /// Получает набор задач.
    /// </summary>
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    /// <summary>
    /// Получает набор проводок времени.
    /// </summary>
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("Projects");
            entity.HasKey(project => project.Id);

            entity.Property(project => project.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(project => project.Code)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(project => project.Name).IsUnique();
            entity.HasIndex(project => project.Code).IsUnique();

            entity.HasMany(project => project.Tasks)
                .WithOne(task => task.Project)
                .HasForeignKey(task => task.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.ToTable("Tasks");
            entity.HasKey(task => task.Id);

            entity.Property(task => task.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.HasIndex(task => task.ProjectId);

            entity.HasMany(task => task.TimeEntries)
                .WithOne(entry => entry.Task)
                .HasForeignKey(entry => entry.TaskId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TimeEntry>(entity =>
        {
            entity.ToTable("TimeEntries");
            entity.HasKey(entry => entry.Id);

            entity.Property(entry => entry.Hours)
                .HasPrecision(5, 2);

            entity.Property(entry => entry.Description)
                .HasMaxLength(200);

            entity.HasIndex(entry => entry.Date);
            entity.HasIndex(entry => entry.TaskId);
        });
    }
}
