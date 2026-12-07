namespace Norbit.BookingSystem.Abstractions;

using Norbit.BookingSystem.Models;

/// <summary>
/// Хранилище бронирований.
/// </summary>
public interface IBookingRepository
{
    /// <summary>
    /// Сохраняет бронирование.
    /// </summary>
    /// <param name="booking">Бронирование для сохранения.</param>
    void Save(Booking booking);
}
