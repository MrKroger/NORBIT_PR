namespace Norbit.BookingSystem.Tests.Fakes;

using Norbit.BookingSystem.Abstractions;

/// <summary>
/// Тестовый двойник генератора идентификаторов с заранее заданным значением.
/// </summary>
public sealed class FakeBookingIdGenerator : IBookingIdGenerator
{
    /// <summary>
    /// Получает или задаёт идентификатор, возвращаемый двойником.
    /// </summary>
    public Guid IdToReturn { get; set; } = Guid.NewGuid();

    /// <inheritdoc />
    public Guid Create() => IdToReturn;
}
