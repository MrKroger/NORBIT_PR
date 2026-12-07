namespace Norbit.BookingSystem.Abstractions;

/// <summary>
/// Хранилище мероприятий.
/// </summary>
public interface IEventRepository
{
    /// <summary>
    /// Проверяет существование мероприятия.
    /// </summary>
    /// <param name="eventId">Идентификатор мероприятия.</param>
    /// <returns><c>true</c>, если мероприятие существует.</returns>
    bool Exists(int eventId);

    /// <summary>
    /// Возвращает количество свободных мест мероприятия.
    /// </summary>
    /// <param name="eventId">Идентификатор мероприятия.</param>
    /// <returns>Количество свободных мест.</returns>
    int GetAvailableSeats(int eventId);

    /// <summary>
    /// Резервирует места мероприятия.
    /// </summary>
    /// <param name="eventId">Идентификатор мероприятия.</param>
    /// <param name="seatsCount">Количество резервируемых мест.</param>
    void ReserveSeats(int eventId, int seatsCount);

    /// <summary>
    /// Освобождает ранее зарезервированные места мероприятия.
    /// </summary>
    /// <param name="eventId">Идентификатор мероприятия.</param>
    /// <param name="seatsCount">Количество освобождаемых мест.</param>
    void ReleaseSeats(int eventId, int seatsCount);
}
