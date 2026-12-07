namespace Norbit.BookingSystem.Abstractions;

/// <summary>
/// Источник текущего времени.
/// </summary>
public interface IClock
{
    /// <summary>
    /// Возвращает текущее время в формате UTC.
    /// </summary>
    DateTimeOffset UtcNow { get; }
}
