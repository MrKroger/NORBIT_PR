# Задание A. Unit-тестирование `BookingService`

Тестовый проект: `BookingSystem.Tests` (MSTest 3.8.3, `Microsoft.NET.Test.Sdk` 17.14.1).
Production-код: `BookingSystem` (classlib, только через интерфейсы, без ветвлений «для тестов»).

## Быстрый запуск

```cmd
dotnet test UnitTesting\BookingSystem.Tests
```

Краткий итог: `всего: 21; сбой: 0; успешно: 21`.

## Наглядный отчёт по каждому критерию задания

```cmd
UnitTesting\run-tests.cmd
```

Скрипт прогоняет тесты **по одному критерию за раз** (с заголовками) и в конце — весь набор.
То же самое вручную, по категориям:

```cmd
dotnet test UnitTesting\BookingSystem.Tests --filter TestCategory=Success
dotnet test UnitTesting\BookingSystem.Tests --filter TestCategory=PaymentFailure
dotnet test UnitTesting\BookingSystem.Tests --filter TestCategory=PaymentException
dotnet test UnitTesting\BookingSystem.Tests --filter TestCategory=Validation
dotnet test UnitTesting\BookingSystem.Tests --filter TestCategory=Availability
dotnet test UnitTesting\BookingSystem.Tests --filter TestCategory=Calculation
```

Подробный список каждого теста (а не только итог):

```cmd
dotnet test UnitTesting\BookingSystem.Tests --logger "console;verbosity=detailed"
```

## Соответствие критериев задания и тестов

| № | Критерий из задания | Категория | Тесты (`dotnet test --filter ...`) | Проверяется |
|---|---|---|---|---|
| 1 | Успешное бронирование | `Success` | `CreateBooking_ValidRequest_ReturnsConfirmedBookingAndCallsDependencies` | возвращаемый `Booking`: id, время, места, сумма, `Confirmed`; вызовы `ReserveSeats`, `Charge` с верной суммой, `Save` |
| 2 | Отказ оплаты | `PaymentFailure` | `CreateBooking_PaymentFails_ReleasesReservedSeatsAndSavesFailedBooking` | статус `PaymentFailed`, `ReleaseSeats` после резерва, бронь сохранена |
| 3 | Исключение платёжного сервиса | `PaymentException` | `CreateBooking_PaymentThrows_ReleasesSeatsAndDoesNotSave` | `Assert.ThrowsException`, места освобождены, `Save` не вызван, исключение проброшено с исходным текстом |
| 4 | Валидация | `Validation` | `InvalidSeatsCount` (0, −1, 11, 100), `NullRequest`, `InvalidEventId` (0, −1), `InvalidCustomerEmail` (null, пусто, пробелы, без `@`), `InvalidPricePerSeat` (0, −1) | корректные типы исключений **и** отсутствие любых внешних вызовов |
| 5 | Проверка доступности | `Availability` | `CreateBooking_EventDoesNotExist_...`, `CreateBooking_NotEnoughSeats_...` | `InvalidOperationException`, нет резерва, оплаты и сохранения |
| 6 | Расчёт суммы | `Calculation` | `CreateBooking_ValidRequest_CalculatesTotalAmount` — `DataRow(1,100,100)`, `(2,500,1000)`, `(3,1250,3750)` | `TotalAmount = SeatsCount × PricePerSeat` |

Итого 11 методов → 21 тестовый случай (параметризованные тесты размножаются по `DataRow`).

## Почему тесты изолированы

- Все зависимости — интерфейсы: `IEventRepository`, `IBookingRepository`, `IPaymentService`, `IClock`, `IBookingIdGenerator`.
- В тестах используются собственные fake-классы (`Fakes/`), а не моки библиотек — так требует задание.
- Каждый тест получает свежие fake-объекты и новый `BookingService` через `[TestInitialize]`.
- Нет обращений к БД, сети, файлам и системным часам: время и `Guid` задаются fake-классами.
- `AssertNoExternalCalls()` проверяет, что при ошибках валидации сервис не трогал внешние ресурсы.

## Про предупреждение NU1900

```
warning NU1900: Не удалось загрузить индекс служб для источника https://api.nuget.org/v3/index.json
```

Это не ошибка тестов и не проблема проекта: в вашей сети недоступен `api.nuget.org`
(пакеты ставятся через зеркало, настроенное в пользовательском `NuGet.Config`).
Предупреждение касается только скачивания базы уязвимостей и на результат не влияет.
Если хочется убрать его из вывода — добавьте в корень репозитория `Directory.Build.props`:

```xml
<Project>
  <PropertyGroup>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
</Project>
```
