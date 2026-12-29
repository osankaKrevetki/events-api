using EventsApi.Application.Services;
using EventsApi.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EventsApi.Application.Background;

/// <summary>
/// Фоновая обработка броней: периодически ищет брони в статусе Pending и обрабатывает их
/// параллельно, имитируя обращение к внешней системе задержкой. Если мероприятие к моменту
/// обработки удалено или произошла непредвиденная ошибка, бронь отклоняется,
/// а место возвращается в пул.
/// </summary>
public class BookingBackgroundService : BackgroundService
{
    /// <summary>Задержка обработки одной брони по умолчанию — имитация внешнего вызова.</summary>
    public static readonly TimeSpan DefaultProcessingDelay = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan PollingInterval = TimeSpan.FromMilliseconds(500);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BookingBackgroundService> _logger;
    private readonly TimeSpan _processingDelay;

    /// <summary>
    /// Создаёт фоновый сервис. Необязательный <paramref name="processingDelay"/>
    /// переопределяет задержку обработки (используется в тестах).
    /// </summary>
    public BookingBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<BookingBackgroundService> logger,
        TimeSpan? processingDelay = null)
    {
        _scopeFactory = scopeFactory;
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
        // Зависимости use case'ов — scoped, поэтому фоновый сервис (синглтон)
        // работает через фабрику scope'ов.
        var pendingIds = await GetPendingBookingIdsAsync(cancellationToken);

        if (pendingIds.Count == 0)
        {
            return;
        }

        _logger.LogInformation("Обработка {Count} броней параллельно", pendingIds.Count);

        // Каждая задача создаёт собственный scope.
        var tasks = pendingIds.Select(id => ProcessBookingAsync(id, cancellationToken));
        await Task.WhenAll(tasks);
    }

    private async Task<List<Guid>> GetPendingBookingIdsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();

        var pending = await bookingService.GetPendingBookingsAsync(cancellationToken);

        return pending.Select(b => b.Id).ToList();
    }

    private async Task ProcessBookingAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            // Искусственная задержка: имитация обращения к внешней системе бронирования.
            await Task.Delay(_processingDelay, cancellationToken);

            using var scope = _scopeFactory.CreateScope();
            var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
            var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();

            var booking = await bookingService.GetBookingByIdAsync(bookingId, cancellationToken);
            var eventExists = await TryGetEventAsync(eventService, booking.EventId, cancellationToken);

            if (!eventExists)
            {
                // Отклонение возвращает бронь в Rejected; место не возвращается,
                // так как событие удалено.
                await bookingService.RejectBookingAsync(bookingId, cancellationToken);
                _logger.LogWarning(
                    "Бронь {BookingId} отклонена: мероприятие {EventId} удалено до обработки",
                    bookingId, booking.EventId);
                return;
            }

            await bookingService.ConfirmBookingAsync(bookingId, cancellationToken);
            _logger.LogInformation("Бронь {BookingId} на мероприятие {EventId} подтверждена",
                bookingId, booking.EventId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Остановка сервиса: бронь остаётся Pending и будет обработана при следующем запуске.
        }
        catch (NotFoundException)
        {
            // Бронь исчезла между выборкой и обработкой: событие удалено по каскаду
            // вместе с бронями либо бронь уже обработана параллельной задачей.
            // Отклонять нечего — просто фиксируем и продолжаем остальные брони.
            _logger.LogInformation(
                "Бронь {BookingId} больше не существует — обработка пропущена", bookingId);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception,
                "Неожиданная ошибка при обработке брони {BookingId}; бронь отклоняется, место возвращается",
                bookingId);

            try
            {
                // Отклонение в отдельном scope: RejectBookingAsync атомарно меняет статус
                // и возвращает зарезервированное место, если событие ещё существует.
                using var scope = _scopeFactory.CreateScope();
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                await bookingService.RejectBookingAsync(bookingId, CancellationToken.None);
            }
            catch (Exception rejectException)
            {
                _logger.LogError(rejectException, "Не удалось отклонить бронь {BookingId}", bookingId);
            }
        }
    }

    private static async Task<bool> TryGetEventAsync(
        IEventService eventService, Guid eventId, CancellationToken cancellationToken)
    {
        try
        {
            await eventService.GetByIdAsync(eventId, cancellationToken);
            return true;
        }
        catch (NotFoundException)
        {
            return false;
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
