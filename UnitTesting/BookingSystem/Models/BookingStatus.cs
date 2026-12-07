namespace Norbit.BookingSystem.Models;

/// <summary>
/// Статус бронирования.
/// </summary>
public enum BookingStatus
{
    /// <summary>
    /// Бронирование подтверждено, оплата прошла успешно.
    /// </summary>
    Confirmed,

    /// <summary>
    /// Оплата не прошла, бронирование сохранено с признаком ошибки.
    /// </summary>
    PaymentFailed
}
