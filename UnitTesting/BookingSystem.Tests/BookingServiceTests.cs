namespace Norbit.BookingSystem.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Norbit.BookingSystem.Models;
using Norbit.BookingSystem.Tests.Fakes;

/// <summary>
/// Unit-тесты сервиса бронирования BookingService.
/// </summary>
[TestClass]
public sealed class BookingServiceTests
{
    private const int ValidEventId = 1;
    private const int ValidSeatsCount = 2;
    private const decimal ValidPricePerSeat = 100m;
    private const string ValidEmail = "customer@example.com";

    private FakeEventRepository _eventRepository = null!;
    private FakeBookingRepository _bookingRepository = null!;
    private FakePaymentService _paymentService = null!;
    private FakeClock _clock = null!;
    private FakeBookingIdGenerator _idGenerator = null!;
    private BookingService _service = null!;

    /// <summary>
    /// Создаёт новые fake-объекты и сервис перед каждым тестом.
    /// </summary>
    [TestInitialize]
    public void SetUp()
    {
        _eventRepository = new FakeEventRepository
        {
            EventExists = true,
            AvailableSeats = 10
        };

        _bookingRepository = new FakeBookingRepository();
        _paymentService = new FakePaymentService();
        _clock = new FakeClock();
        _idGenerator = new FakeBookingIdGenerator();

        _service = new BookingService(
            _eventRepository,
            _bookingRepository,
            _paymentService,
            _clock,
            _idGenerator);
    }

    /// <summary>
    /// Проверяет успешное бронирование: поля результата, статус Confirmed
    /// и вызовы зависимостей.
    /// </summary>
    [TestMethod]
    [TestCategory("Success")]
    public void CreateBooking_ValidRequest_ReturnsConfirmedBookingAndCallsDependencies()
    {
        // Arrange
        BookingRequest request = CreateValidRequest();

        // Act
        Booking result = _service.CreateBooking(request);

        // Assert
        Assert.AreEqual(_idGenerator.IdToReturn, result.Id);
        Assert.AreEqual(_clock.UtcNow, result.CreatedAt);
        Assert.AreEqual(ValidEventId, result.EventId);
        Assert.AreEqual(ValidEmail, result.CustomerEmail);
        Assert.AreEqual(ValidSeatsCount, result.SeatsCount);
        Assert.AreEqual(ValidSeatsCount * ValidPricePerSeat, result.TotalAmount);
        Assert.AreEqual(BookingStatus.Confirmed, result.Status);

        Assert.AreEqual(1, _eventRepository.ReserveSeatsCallCount);
        Assert.AreEqual(ValidSeatsCount, _eventRepository.LastReservedSeats);
        Assert.AreEqual(1, _paymentService.ChargeCallCount);
        Assert.AreEqual(ValidSeatsCount * ValidPricePerSeat, _paymentService.LastChargedAmount);
        Assert.AreEqual(1, _bookingRepository.SaveCallCount);
    }

    /// <summary>
    /// Проверяет отказ оплаты: статус PaymentFailed, освобождение мест
    /// и сохранение бронирования.
    /// </summary>
    [TestMethod]
    [TestCategory("PaymentFailure")]
    public void CreateBooking_PaymentFails_ReleasesReservedSeatsAndSavesFailedBooking()
    {
        // Arrange
        _paymentService.Result = false;
        BookingRequest request = CreateValidRequest();

        // Act
        Booking result = _service.CreateBooking(request);

        // Assert
        Assert.AreEqual(BookingStatus.PaymentFailed, result.Status);
        Assert.AreEqual(1, _eventRepository.ReserveSeatsCallCount);
        Assert.AreEqual(1, _eventRepository.ReleaseSeatsCallCount);
        Assert.AreEqual(ValidSeatsCount, _eventRepository.LastReleasedSeats);
        Assert.AreEqual(1, _bookingRepository.SaveCallCount);
        Assert.AreEqual(BookingStatus.PaymentFailed, _bookingRepository.SavedBooking?.Status);
    }

    /// <summary>
    /// Проверяет исключение платёжного сервиса: освобождение мест,
    /// отсутствие сохранения и проброс исходного исключения.
    /// </summary>
    [TestMethod]
    [TestCategory("PaymentException")]
    public void CreateBooking_PaymentThrows_ReleasesSeatsAndDoesNotSave()
    {
        // Arrange
        _paymentService.ExceptionToThrow = new InvalidOperationException("Платёжный шлюз недоступен.");
        BookingRequest request = CreateValidRequest();

        // Act / Assert
        InvalidOperationException exception = Assert.ThrowsException<InvalidOperationException>(
            () => _service.CreateBooking(request));

        Assert.AreEqual("Платёжный шлюз недоступен.", exception.Message);
        Assert.AreEqual(1, _eventRepository.ReserveSeatsCallCount);
        Assert.AreEqual(1, _eventRepository.ReleaseSeatsCallCount);
        Assert.AreEqual(ValidSeatsCount, _eventRepository.LastReleasedSeats);
        Assert.AreEqual(0, _bookingRepository.SaveCallCount);
    }

    /// <summary>
    /// Проверяет валидацию количества мест для недопустимых значений.
    /// </summary>
    /// <param name="seatsCount">Проверяемое количество мест.</param>
    [TestCategory("Validation")]
    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(11)]
    [DataRow(100)]
    public void CreateBooking_InvalidSeatsCount_ThrowsArgumentOutOfRangeException(int seatsCount)
    {
        // Arrange
        BookingRequest request = CreateValidRequest() with { SeatsCount = seatsCount };

        // Act / Assert
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => _service.CreateBooking(request));

        AssertNoExternalCalls();
    }

    /// <summary>
    /// Проверяет валидацию null-запроса.
    /// </summary>
    [TestMethod]
    [TestCategory("Validation")]
    public void CreateBooking_NullRequest_ThrowsArgumentNullException()
    {
        // Act / Assert
        Assert.ThrowsException<ArgumentNullException>(
            () => _service.CreateBooking(null!));

        AssertNoExternalCalls();
    }

    /// <summary>
    /// Проверяет валидацию идентификатора мероприятия.
    /// </summary>
    /// <param name="eventId">Проверяемый идентификатор мероприятия.</param>
    [TestCategory("Validation")]
    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void CreateBooking_InvalidEventId_ThrowsArgumentOutOfRangeException(int eventId)
    {
        // Arrange
        BookingRequest request = CreateValidRequest() with { EventId = eventId };

        // Act / Assert
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => _service.CreateBooking(request));

        AssertNoExternalCalls();
    }

    /// <summary>
    /// Проверяет валидацию электронной почты.
    /// </summary>
    /// <param name="email">Проверяемая электронная почта.</param>
    [TestCategory("Validation")]
    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("no-at-sign.example.com")]
    public void CreateBooking_InvalidCustomerEmail_ThrowsArgumentException(string? email)
    {
        // Arrange
        BookingRequest request = CreateValidRequest() with { CustomerEmail = email! };

        // Act / Assert
        Assert.ThrowsException<ArgumentException>(
            () => _service.CreateBooking(request));

        AssertNoExternalCalls();
    }

    /// <summary>
    /// Проверяет валидацию цены за место.
    /// </summary>
    /// <param name="pricePerSeat">Проверяемая цена за место.</param>
    [TestCategory("Validation")]
    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void CreateBooking_InvalidPricePerSeat_ThrowsArgumentOutOfRangeException(int pricePerSeat)
    {
        // Arrange
        BookingRequest request = CreateValidRequest() with { PricePerSeat = pricePerSeat };

        // Act / Assert
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => _service.CreateBooking(request));

        AssertNoExternalCalls();
    }

    /// <summary>
    /// Проверяет сценарий, когда мероприятие не существует.
    /// </summary>
    [TestMethod]
    [TestCategory("Availability")]
    public void CreateBooking_EventDoesNotExist_ThrowsInvalidOperationException()
    {
        // Arrange
        _eventRepository.EventExists = false;
        BookingRequest request = CreateValidRequest();

        // Act / Assert
        Assert.ThrowsException<InvalidOperationException>(
            () => _service.CreateBooking(request));

        AssertNoExternalCalls();
    }

    /// <summary>
    /// Проверяет сценарий, когда свободных мест меньше запрошенного.
    /// </summary>
    [TestMethod]
    [TestCategory("Availability")]
    public void CreateBooking_NotEnoughSeats_ThrowsInvalidOperationException()
    {
        // Arrange
        _eventRepository.AvailableSeats = 1;
        BookingRequest request = CreateValidRequest();

        // Act / Assert
        Assert.ThrowsException<InvalidOperationException>(
            () => _service.CreateBooking(request));

        AssertNoExternalCalls();
    }

    /// <summary>
    /// Проверяет расчёт итоговой суммы для нескольких комбинаций.
    /// </summary>
    /// <param name="seatsCount">Количество мест.</param>
    /// <param name="pricePerSeat">Цена за место.</param>
    /// <param name="expectedTotal">Ожидаемая итоговая сумма.</param>
    [TestCategory("Calculation")]
    [DataTestMethod]
    [DataRow(1, 100, 100)]
    [DataRow(2, 500, 1000)]
    [DataRow(3, 1250, 3750)]
    public void CreateBooking_ValidRequest_CalculatesTotalAmount(
        int seatsCount,
        int pricePerSeat,
        int expectedTotal)
    {
        // Arrange
        _eventRepository.AvailableSeats = 10;
        BookingRequest request = CreateValidRequest() with
        {
            SeatsCount = seatsCount,
            PricePerSeat = pricePerSeat
        };

        // Act
        Booking result = _service.CreateBooking(request);

        // Assert
        Assert.AreEqual((decimal)expectedTotal, result.TotalAmount);
        Assert.AreEqual(BookingStatus.Confirmed, result.Status);
    }

    private static BookingRequest CreateValidRequest() =>
        new BookingRequest(
            EventId: ValidEventId,
            CustomerEmail: ValidEmail,
            SeatsCount: ValidSeatsCount,
            PricePerSeat: ValidPricePerSeat);

    private void AssertNoExternalCalls()
    {
        Assert.AreEqual(0, _eventRepository.ReserveSeatsCallCount);
        Assert.AreEqual(0, _eventRepository.ReleaseSeatsCallCount);
        Assert.AreEqual(0, _paymentService.ChargeCallCount);
        Assert.AreEqual(0, _bookingRepository.SaveCallCount);
    }
}

