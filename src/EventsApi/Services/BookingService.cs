using EventsApi.DataAccess;
using EventsApi.Exceptions;
using EventsApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EventsApi.Services;

/// <summary>
/// Реализация IBookingService поверх AppDbContext. Бронь можно создать только для
/// существующего мероприятия; место резервируется в критической секции, что исключает
/// овербукинг при конкурентных запросах. Время создания и обработки берётся из TimeProvider.
/// </summary>
public class BookingService : IBookingService
{
    /// <summary>
    /// Критическая секция «резервирование места + создание брони» и симметричное
    /// «отклонение + возврат места». Static: сервис scoped, а синхронизировать нужно
    /// все экземпляры (в том числе параллельные scope из фонового сервиса и тестов).
    /// SemaphoreSlim вместо lock — внутри секции есть await (EF-запросы и SaveChangesAsync).
    /// </summary>
    private static readonly SemaphoreSlim BookingLock = new(1, 1);

    private readonly AppDbContext _context;
    private readonly TimeProvider _timeProvider;

    /// <summary>Создаёт сервис броней поверх контекста базы данных.</summary>
    public BookingService(AppDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        await BookingLock.WaitAsync(cancellationToken);
        try
        {
            var existingEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken)
                ?? throw new NotFoundException($"Мероприятие с id '{eventId}' не найдено.");

            if (!existingEvent.TryReserveSeats())
            {
                throw new NoAvailableSeatsException();
            }

            var booking = Booking.CreatePending(eventId, _timeProvider.GetUtcNow().UtcDateTime);
            _context.Bookings.Add(booking);

            // Один SaveChangesAsync сохраняет и новую бронь, и уменьшенное
            // AvailableSeats события — оба объекта отслеживаются одним контекстом.
            await _context.SaveChangesAsync(cancellationToken);

            return booking;
        }
        finally
        {
            BookingLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<Booking> GetBookingByIdAsync(
        Guid bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await _context.Bookings.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);

        return booking ?? throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<Booking>> GetPendingBookingsAsync(
        CancellationToken cancellationToken = default)
    {
        var pending = await _context.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Pending)
            .ToListAsync(cancellationToken);

        return pending;
    }

    /// <inheritdoc />
    public async Task ConfirmBookingAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await GetTrackedBookingAsync(bookingId, cancellationToken);

        // Уже обработанная бронь пропускается: фоновый сервис мог подобрать её повторно.
        if (booking.Status == BookingStatus.Pending)
        {
            booking.Confirm(_timeProvider.GetUtcNow().UtcDateTime);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task RejectBookingAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        await BookingLock.WaitAsync(cancellationToken);
        try
        {
            var booking = await GetTrackedBookingAsync(bookingId, cancellationToken);

            if (booking.Status != BookingStatus.Pending)
            {
                return;
            }

            booking.Reject(_timeProvider.GetUtcNow().UtcDateTime);

            // Зарезервированное место возвращается в пул, если событие ещё существует.
            var existingEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == booking.EventId, cancellationToken);

            if (existingEvent is not null)
            {
                existingEvent.ReleaseSeats();
            }

            await _context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            BookingLock.Release();
        }
    }

    private async Task<Booking> GetTrackedBookingAsync(
        Guid bookingId, CancellationToken cancellationToken)
    {
        var booking = await _context.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);

        return booking ?? throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");
    }
}
