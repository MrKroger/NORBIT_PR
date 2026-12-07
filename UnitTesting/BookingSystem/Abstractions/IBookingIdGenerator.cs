namespace Norbit.BookingSystem.Abstractions;

/// <summary>
/// Генератор идентификаторов бронирований.
/// </summary>
public interface IBookingIdGenerator
{
    /// <summary>
    /// Создаёт новый идентификатор бронирования.
    /// </summary>
    /// <returns>Уникальный идентификатор.</returns>
    Guid Create();
}
