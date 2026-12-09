using EventsApi.Exceptions;
using EventsApi.Models;

namespace EventsApi.Services;

/// <summary>
/// Реализация IBookingService с хранением броней в памяти приложения.
/// Бронь можно создать только для существующего мероприятия: отсутствие мероприятия
/// приводит к NotFoundException (404 на уровне API). Время создания и обработки
/// берётся из TimeProvider, чтобы тесты могли подставлять фиксированное время.
/// </summary>
public class BookingService : IBookingService
{
    private readonly IEventService _eventService;
    private readonly TimeProvider _timeProvider;
    private readonly List<Booking> _bookings = new();
    private readonly object _lock = new();

    /// <summary>
    /// Замок критической секции «проверка свободных мест + резервирование + создание брони»
    /// и симметричного освобождения места при отклонении: в любой момент времени только
    /// один поток проходит через пару «проверка + изменение», что исключает овербукинг.
    /// </summary>
    private readonly object _bookingLock = new();

    /// <summary>Создаёт сервис броней поверх сервиса мероприятий.</summary>
    public BookingService(IEventService eventService, TimeProvider timeProvider)
    {
        _eventService = eventService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        lock (_bookingLock)
        {
            // Критическая секция: проверка и резервирование места (GetById бросает
            // NotFoundException для отсутствующего события) и создание брони — атомарны.
            _eventService.GetById(eventId);

            if (!_eventService.TryReserveSeats(eventId))
            {
                throw new NoAvailableSeatsException();
            }

            var booking = Booking.CreatePending(eventId, _timeProvider.GetUtcNow().UtcDateTime);

            lock (_lock)
            {
                _bookings.Add(booking);
            }

            return Task.FromResult(booking);
        }
    }

    /// <inheritdoc />
    public Task<Booking> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId)
                ?? throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");

            return Task.FromResult(booking);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyCollection<Booking>> GetPendingBookingsAsync(
        CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var pending = _bookings.Where(b => b.Status == BookingStatus.Pending).ToList();

            return Task.FromResult<IReadOnlyCollection<Booking>>(pending);
        }
    }

    /// <inheritdoc />
    public Task ConfirmBookingAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
        ProcessAsync(bookingId, booking => booking.Confirm(UtcNow()));

    /// <inheritdoc />
    public Task RejectBookingAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        Guid eventId;

        lock (_bookingLock)
        {
            lock (_lock)
            {
                var index = _bookings.FindIndex(b => b.Id == bookingId);
                if (index < 0)
                {
                    throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");
                }

                if (_bookings[index].Status != BookingStatus.Pending)
                {
                    return Task.CompletedTask;
                }

                eventId = _bookings[index].EventId;
                _bookings[index] = _bookings[index].Reject(UtcNow());
            }

            // Зарезервированное место возвращается в пул, если событие ещё существует.
            try
            {
                _eventService.ReleaseSeats(eventId);
            }
            catch (NotFoundException)
            {
                // Событие удалено — возвращать нечего.
            }
        }

        return Task.CompletedTask;
    }

    private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Меняет статус брони. Уже обработанная бронь (не Pending) пропускается без изменений:
    /// фоновый сервис мог подобрать её повторно, пока результат первой обработки не был виден.
    /// </summary>
    private Task ProcessAsync(Guid bookingId, Func<Booking, Booking> process)
    {
        lock (_lock)
        {
            var index = _bookings.FindIndex(b => b.Id == bookingId);
            if (index < 0)
            {
                throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");
            }

            if (_bookings[index].Status != BookingStatus.Pending)
            {
                return Task.CompletedTask;
            }

            _bookings[index] = process(_bookings[index]);
        }

        return Task.CompletedTask;
    }
}
