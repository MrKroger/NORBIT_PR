namespace Norbit.BookingSystem.Tests.Fakes;

using Norbit.BookingSystem.Abstractions;

/// <summary>
/// Тестовый двойник хранилища мероприятий с настраиваемым поведением.
/// </summary>
public sealed class FakeEventRepository : IEventRepository
{
    /// <summary>
    /// Получает или задаёт признак существования мероприятия.
    /// </summary>
    public bool EventExists { get; set; } = true;

    /// <summary>
    /// Получает или задаёт количество свободных мест.
    /// </summary>
    public int AvailableSeats { get; set; }

    /// <summary>
    /// Получает количество вызовов ReserveSeats.
    /// </summary>
    public int ReserveSeatsCallCount { get; private set; }

    /// <summary>
    /// Получает количество вызовов ReleaseSeats.
    /// </summary>
    public int ReleaseSeatsCallCount { get; private set; }

    /// <summary>
    /// Получает количество мест, переданное в последний вызов ReserveSeats.
    /// </summary>
    public int LastReservedSeats { get; private set; }

    /// <summary>
    /// Получает количество мест, переданное в последний вызов ReleaseSeats.
    /// </summary>
    public int LastReleasedSeats { get; private set; }

    /// <inheritdoc />
    public bool Exists(int eventId) => EventExists;

    /// <inheritdoc />
    public int GetAvailableSeats(int eventId) => AvailableSeats;

    /// <inheritdoc />
    public void ReserveSeats(int eventId, int seatsCount)
    {
        ReserveSeatsCallCount++;
        LastReservedSeats = seatsCount;
    }

    /// <inheritdoc />
    public void ReleaseSeats(int eventId, int seatsCount)
    {
        ReleaseSeatsCallCount++;
        LastReleasedSeats = seatsCount;
    }
}
