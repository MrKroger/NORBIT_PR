namespace Norbit.BookingSystem.Tests.Fakes;

using Norbit.BookingSystem.Abstractions;

/// <summary>
/// Тестовый двойник платёжного сервиса с настраиваемым поведением.
/// </summary>
public sealed class FakePaymentService : IPaymentService
{
    /// <summary>
    /// Получает или задаёт результат оплаты.
    /// </summary>
    public bool Result { get; set; } = true;

    /// <summary>
    /// Получает или задаёт исключение, которое нужно выбросить при оплате.
    /// </summary>
    public Exception? ExceptionToThrow { get; set; }

    /// <summary>
    /// Получает количество вызовов Charge.
    /// </summary>
    public int ChargeCallCount { get; private set; }

    /// <summary>
    /// Получает сумму, переданную в последний вызов Charge.
    /// </summary>
    public decimal LastChargedAmount { get; private set; }

    /// <summary>
    /// Получает электронную почту, переданную в последний вызов Charge.
    /// </summary>
    public string? LastChargedEmail { get; private set; }

    /// <inheritdoc />
    public bool Charge(string customerEmail, decimal amount)
    {
        ChargeCallCount++;
        LastChargedEmail = customerEmail;
        LastChargedAmount = amount;

        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }

        return Result;
    }
}
