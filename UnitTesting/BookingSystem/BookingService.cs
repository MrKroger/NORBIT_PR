namespace Norbit.BookingSystem;

using Norbit.BookingSystem.Abstractions;
using Norbit.BookingSystem.Models;

/// <summary>
/// Сервис бронирования мест на мероприятия.
/// </summary>
public sealed class BookingService
{
    private const int MinSeatsCount = 1;
    private const int MaxSeatsCount = 10;

    private readonly IEventRepository _eventRepository;
    private readonly IBookingRepository _bookingRepository;
    private readonly IPaymentService _paymentService;
    private readonly IClock _clock;
    private readonly IBookingIdGenerator _idGenerator;

    /// <summary>
    /// Инициализирует новый экземпляр сервиса бронирования.
    /// </summary>
    /// <param name="eventRepository">Хранилище мероприятий.</param>
    /// <param name="bookingRepository">Хранилище бронирований.</param>
    /// <param name="paymentService">Платёжный сервис.</param>
    /// <param name="clock">Источник текущего времени.</param>
    /// <param name="idGenerator">Генератор идентификаторов бронирований.</param>
    public BookingService(
        IEventRepository eventRepository,
        IBookingRepository bookingRepository,
        IPaymentService paymentService,
        IClock clock,
        IBookingIdGenerator idGenerator)
    {
        _eventRepository = eventRepository ?? throw new ArgumentNullException(nameof(eventRepository));
        _bookingRepository = bookingRepository ?? throw new ArgumentNullException(nameof(bookingRepository));
        _paymentService = paymentService ?? throw new ArgumentNullException(nameof(paymentService));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _idGenerator = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
    }

    /// <summary>
    /// Создаёт бронирование по запросу.
    /// </summary>
    /// <param name="request">Запрос на бронирование.</param>
    /// <returns>Созданное бронирование.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если запрос равен <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается при недопустимом количестве мест, цене или идентификаторе мероприятия.</exception>
    /// <exception cref="ArgumentException">Выбрасывается при некорректной электронной почте.</exception>
    /// <exception cref="InvalidOperationException">Выбрасывается, если мероприятие не найдено или мест недостаточно.</exception>
    public Booking CreateBooking(BookingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateRequest(request);

        if (!_eventRepository.Exists(request.EventId))
        {
            throw new InvalidOperationException(
                $"Мероприятие с идентификатором {request.EventId} не найдено.");
        }

        int availableSeats = _eventRepository.GetAvailableSeats(request.EventId);
        if (availableSeats < request.SeatsCount)
        {
            throw new InvalidOperationException(
                $"Недостаточно свободных мест: запрошено {request.SeatsCount}, доступно {availableSeats}.");
        }

        decimal totalAmount = request.SeatsCount * request.PricePerSeat;
        Guid bookingId = _idGenerator.Create();
        DateTimeOffset createdAt = _clock.UtcNow;

        _eventRepository.ReserveSeats(request.EventId, request.SeatsCount);

        bool paymentSucceeded;
        try
        {
            paymentSucceeded = _paymentService.Charge(request.CustomerEmail, totalAmount);
        }
        catch (Exception)
        {
            // Платёжный шлюз может упасть по любой причине: необходимо гарантированно
            // вернуть зарезервированные места и пробросить исходное исключение наверх.
            _eventRepository.ReleaseSeats(request.EventId, request.SeatsCount);
            throw;
        }

        if (!paymentSucceeded)
        {
            _eventRepository.ReleaseSeats(request.EventId, request.SeatsCount);

            Booking failedBooking = new Booking(
                bookingId,
                request.EventId,
                request.CustomerEmail,
                request.SeatsCount,
                totalAmount,
                createdAt,
                BookingStatus.PaymentFailed);

            _bookingRepository.Save(failedBooking);
            return failedBooking;
        }

        Booking booking = new Booking(
            bookingId,
            request.EventId,
            request.CustomerEmail,
            request.SeatsCount,
            totalAmount,
            createdAt,
            BookingStatus.Confirmed);

        _bookingRepository.Save(booking);
        return booking;
    }

    private static void ValidateRequest(BookingRequest request)
    {
        if (request.EventId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.EventId),
                request.EventId,
                "Идентификатор мероприятия должен быть больше нуля.");
        }

        if (string.IsNullOrWhiteSpace(request.CustomerEmail) ||
            !request.CustomerEmail.Contains('@'))
        {
            throw new ArgumentException(
                "Электронная почта должна быть непустой и содержать символ '@'.",
                nameof(request.CustomerEmail));
        }

        if (request.SeatsCount < MinSeatsCount || request.SeatsCount > MaxSeatsCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.SeatsCount),
                request.SeatsCount,
                $"Количество мест должно находиться в диапазоне от {MinSeatsCount} до {MaxSeatsCount}.");
        }

        if (request.PricePerSeat <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PricePerSeat),
                request.PricePerSeat,
                "Цена за место должна быть больше нуля.");
        }
    }
}
