namespace Norbit.BookingSystem.Abstractions;

/// <summary>
/// Платёжный сервис.
/// </summary>
public interface IPaymentService
{
    /// <summary>
    /// Списывает сумму с заказчика.
    /// </summary>
    /// <param name="customerEmail">Электронная почта заказчика.</param>
    /// <param name="amount">Списываемая сумма.</param>
    /// <returns><c>true</c>, если оплата прошла успешно.</returns>
    bool Charge(string customerEmail, decimal amount);
}
