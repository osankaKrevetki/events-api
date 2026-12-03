using EventsApi.Exceptions;
using EventsApi.Services;

namespace EventsApi.Background;

/// <summary>
/// Фоновая обработка броней: периодически ищет брони в статусе Pending,
/// имитирует обращение к внешней системе задержкой и подтверждает их.
/// Если мероприятие к моменту обработки удалено, бронь отклоняется.
/// </summary>
public class BookingBackgroundService : BackgroundService
{
    /// <summary>Задержка обработки одной брони по умолчанию — имитация внешнего вызова.</summary>
    public static readonly TimeSpan DefaultProcessingDelay = TimeSpan.FromSeconds(2);

    private const int MaxDegreeOfParallelism = 3;

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

    private readonly IBookingService _bookingService;
    private readonly IEventService _eventService;
    private readonly ILogger<BookingBackgroundService> _logger;
    private readonly TimeSpan _processingDelay;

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

            if (!await TryDelayAsync(PollInterval, stoppingToken))
            {
                break;
            }
        }

        _logger.LogInformation("Фоновая обработка броней остановлена");
    }

    private async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        var pending = await _bookingService.GetPendingBookingsAsync(cancellationToken);

        // Брони обрабатываются параллельно с ограничением, чтобы очередь
        // не росла по времени линейно при долгих «внешних вызовах».
        await Parallel.ForEachAsync(
            pending,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = MaxDegreeOfParallelism,
                CancellationToken = cancellationToken
            },
            async (booking, token) =>
            {
                // Искусственная задержка: имитация обращения к внешней системе бронирования.
                await Task.Delay(_processingDelay, token);

                try
                {
                    _eventService.GetById(booking.EventId);
                }
                catch (NotFoundException)
                {
                    await _bookingService.RejectBookingAsync(booking.Id, token);
                    _logger.LogWarning(
                        "Бронь {BookingId} отклонена: мероприятие {EventId} удалено до обработки",
                        booking.Id, booking.EventId);
                    return;
                }

                await _bookingService.ConfirmBookingAsync(booking.Id, token);
                _logger.LogInformation("Бронь {BookingId} на мероприятие {EventId} подтверждена",
                    booking.Id, booking.EventId);
            });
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
