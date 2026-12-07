namespace Norbit.BookingSystem.Tests.Fakes;

using Norbit.BookingSystem.Abstractions;

/// <summary>
/// Тестовый двойник источника времени с заранее заданным значением.
/// </summary>
public sealed class FakeClock : IClock
{
    /// <summary>
    /// Получает или задаёт текущее время, возвращаемое двойником.
    /// </summary>
    public DateTimeOffset UtcNow { get; set; } =
        new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
}
