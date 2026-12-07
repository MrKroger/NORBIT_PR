namespace Norbit.BookingSystem.Tests.Fakes;

using Norbit.BookingSystem.Abstractions;
using Norbit.BookingSystem.Models;

/// <summary>
/// Тестовый двойник хранилища бронирований.
/// </summary>
public sealed class FakeBookingRepository : IBookingRepository
{
    /// <summary>
    /// Получает количество вызовов Save.
    /// </summary>
    public int SaveCallCount { get; private set; }

    /// <summary>
    /// Получает последнее сохранённое бронирование или <c>null</c>.
    /// </summary>
    public Booking? SavedBooking { get; private set; }

    /// <inheritdoc />
    public void Save(Booking booking)
    {
        SaveCallCount++;
        SavedBooking = booking;
    }
}
