namespace Norbit.TimeTracking;

using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Norbit.TimeTracking.Data;
using Norbit.TimeTracking.Services;

/// <summary>
/// Точка входа веб-сервиса учёта рабочего времени.
/// </summary>
public static class Program
{
    /// <summary>
    /// Конфигурирует и запускает приложение.
    /// </summary>
    /// <param name="args">Аргументы командной строки.</param>
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();
        builder.Services.AddDbContext<TimeTrackingDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("TimeTracking")));

        // CORS нужен только для режима разработки клиента (`npm run dev` на порту 5173).
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("client-dev", policy => policy
                .WithOrigins("http://localhost:5173")
                .AllowAnyHeader()
                .AllowAnyMethod());
        });

        builder.Services.AddScoped<TimeEntryService>();

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Time Tracking API",
                Version = "v1",
                Description = "Веб-сервис учёта рабочего времени (вариант 1)."
            });

            string xmlPath = Path.Combine(
                AppContext.BaseDirectory,
                $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");

            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        WebApplication app = builder.Build();

        using (IServiceScope scope = app.Services.CreateScope())
        {
            TimeTrackingDbContext db =
                scope.ServiceProvider.GetRequiredService<TimeTrackingDbContext>();
            db.Database.EnsureCreated();

            // Демо-данные заполняются только в пустую базу: интерфейс и Swagger
            // сразу показывают примеры, а повторный запуск данные не дублирует.
            DemoDataSeeder.Seed(db);
        }

        app.UseExceptionHandler();
        app.UseSwagger();
        app.UseSwaggerUI();

        // Одностраничное приложение Vue лежит в wwwroot и раздаётся тем же сервисом.
        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.UseCors("client-dev");

        app.MapControllers();

        app.Run();
    }
}
