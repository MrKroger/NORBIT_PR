namespace Norbit.TimeTracking.Services;

/// <summary>
/// Исключение бизнес-логики, которое превращается в ProblemDetails
/// с заданным HTTP-статусом.
/// </summary>
public sealed class ApiException : Exception
{
    /// <summary>
    /// Инициализирует новый экземпляр исключения.
    /// </summary>
    /// <param name="statusCode">HTTP-статус ответа.</param>
    /// <param name="title">Краткое описание проблемы.</param>
    /// <param name="message">Подробное описание проблемы.</param>
    public ApiException(int statusCode, string title, string message)
        : base(message)
    {
        StatusCode = statusCode;
        Title = title;
    }

    /// <summary>
    /// Получает HTTP-статус ответа.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Получает краткое описание проблемы.
    /// </summary>
    public string Title { get; }
}
