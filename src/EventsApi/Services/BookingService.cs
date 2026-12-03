using EventsApi.Exceptions;
using EventsApi.Models;

namespace EventsApi.Services;

/// <summary>
/// Реализация IBookingService с хранением броней в памяти приложения.
/// Бронь можно создать только для существующего мероприятия: отсутствие мероприятия
/// приводит к NotFoundException (404 на уровне API).
/// </summary>
public class BookingService : IBookingService
{
    private readonly IEventService _eventService;
    private readonly List<Booking> _bookings = new();
    private readonly object _lock = new();

    /// <summary>Создаёт сервис броней поверх сервиса мероприятий.</summary>
    public BookingService(IEventService eventService)
    {
        _eventService = eventService;
    }

    /// <inheritdoc />
    public Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        // GetById бросает NotFoundException, если мероприятие не существует или было удалено.
        _eventService.GetById(eventId);

        var booking = Booking.CreatePending(eventId, DateTime.UtcNow);

        lock (_lock)
        {
            _bookings.Add(booking);
        }

        return Task.FromResult(booking);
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
        ProcessAsync(bookingId, booking => booking.Confirm(DateTime.UtcNow));

    /// <inheritdoc />
    public Task RejectBookingAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
        ProcessAsync(bookingId, booking => booking.Reject(DateTime.UtcNow));

    private Task ProcessAsync(Guid bookingId, Func<Booking, Booking> process)
    {
        lock (_lock)
        {
            var index = _bookings.FindIndex(b => b.Id == bookingId);
            if (index < 0)
            {
                throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");
            }

            _bookings[index] = process(_bookings[index]);
        }

        return Task.CompletedTask;
    }
}
