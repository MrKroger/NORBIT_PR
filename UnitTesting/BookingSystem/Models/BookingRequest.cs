namespace Norbit.BookingSystem.Models;

/// <summary>
/// Запрос на создание бронирования.
/// </summary>
/// <param name="EventId">Идентификатор мероприятия.</param>
/// <param name="CustomerEmail">Электронная почта заказчика.</param>
/// <param name="SeatsCount">Количество мест.</param>
/// <param name="PricePerSeat">Цена за одно место.</param>
public sealed record BookingRequest(
    int EventId,
    string CustomerEmail,
    int SeatsCount,
    decimal PricePerSeat);
