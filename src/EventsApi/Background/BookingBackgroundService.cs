using EventsApi.Exceptions;
using EventsApi.Models;
using EventsApi.Services;

namespace EventsApi.Background;

/// <summary>
/// Фоновая обработка броней: периодически ищет брони в статусе Pending и обрабатывает их
/// параллельно (Task.WhenAll), имитируя обращение к внешней системе задержкой.
/// Если мероприятие к моменту обработки удалено или произошла непредвиденная ошибка,
/// бронь отклоняется, а место возвращается в пул.
/// </summary>
public class BookingBackgroundService : BackgroundService
{
    /// <summary>Задержка обработки одной брони по умолчанию — имитация внешнего вызова.</summary>
    public static readonly TimeSpan DefaultProcessingDelay = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan PollingInterval = TimeSpan.FromMilliseconds(500);

    private readonly IBookingService _bookingService;
    private readonly IEventService _eventService;
    private readonly ILogger<BookingBackgroundService> _logger;
    private readonly TimeSpan _processingDelay;

    /// <summary>
    /// Семафор защиты записи в хранилища: асинхронный аналог lock
    /// (lock нельзя использовать с await внутри заблокированного блока).
    /// </summary>
    private readonly SemaphoreSlim _processingSemaphore = new(1, 1);

    /// <summary>
    /// Создаёт фоновый сервис. Необязательный <paramref name="processingDelay"/>
    /// переопределяет задержку обработки (используется в тестах).
    /// </summary>
    public BookingBackgroundService(
        IBookingService bookingService,
        IEventService eventService,
        ILogger<BookingBackgroundService> logger,
        TimeSpan? processingDelay = null)
    {
        _bookingService = bookingService;
        _eventService = eventService;
        _logger = logger;
        _processingDelay = processingDelay ?? DefaultProcessingDelay;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Фоновая обработка броней запущена");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Ошибка при фоновой обработке броней");
            }

            if (!await TryDelayAsync(PollingInterval, stoppingToken))
            {
                break;
            }
        }

        _logger.LogInformation("Фоновая обработка броней остановлена");
    }

    private async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        var pendingBookings = (await _bookingService.GetPendingBookingsAsync(cancellationToken)).ToList();

        if (pendingBookings.Count == 0)
        {
            return;
        }

        _logger.LogInformation("Обработка {Count} броней параллельно", pendingBookings.Count);

        // Задержки выполняются параллельно, запись в хранилища сериализуется семафором.
        var tasks = pendingBookings.Select(booking => ProcessBookingAsync(booking, cancellationToken));
        await Task.WhenAll(tasks);
    }

    private async Task ProcessBookingAsync(Booking booking, CancellationToken cancellationToken)
    {
        try
        {
            // Искусственная задержка: имитация обращения к внешней системе бронирования.
            // Выполняется до захвата семафора, чтобы задержки нескольких броней шли параллельно.
            await Task.Delay(_processingDelay, cancellationToken);

            await _processingSemaphore.WaitAsync(cancellationToken);
            try
            {
                var existingEvent = TryGetEvent(booking.EventId);

                if (existingEvent is null)
                {
                    // Бронь отклоняется; место не возвращается, так как событие удалено.
                    await _bookingService.RejectBookingAsync(booking.Id, cancellationToken);
                    _logger.LogWarning(
                        "Бронь {BookingId} отклонена: мероприятие {EventId} удалено до обработки",
                        booking.Id, booking.EventId);
                    return;
                }

                await _bookingService.ConfirmBookingAsync(booking.Id, cancellationToken);
                _logger.LogInformation("Бронь {BookingId} на мероприятие {EventId} подтверждена",
                    booking.Id, booking.EventId);
            }
            finally
            {
                _processingSemaphore.Release();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Остановка сервиса: бронь остаётся Pending и будет обработана при следующем запуске.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception,
                "Неожиданная ошибка при обработке брони {BookingId}; бронь отклоняется, место возвращается",
                booking.Id);

            try
            {
                // Отклоняем бронь вне семафора: RejectBookingAsync атомарно меняет статус
                // и возвращает зарезервированное место, если событие ещё существует.
                await _bookingService.RejectBookingAsync(booking.Id, CancellationToken.None);
            }
            catch (Exception rejectException)
            {
                _logger.LogError(rejectException, "Не удалось отклонить бронь {BookingId}", booking.Id);
            }
        }
    }

    private Event? TryGetEvent(Guid eventId)
    {
        try
        {
            return _eventService.GetById(eventId);
        }
        catch (NotFoundException)
        {
            return null;
        }
    }

    private static async Task<bool> TryDelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
