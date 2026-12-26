using EventsApi.DataAccess;
using EventsApi.DataAccess.Repositories;
using EventsApi.Exceptions;
using EventsApi.Models;

namespace EventsApi.Services;

/// <summary>
/// Реализация IBookingService поверх репозиториев броней и мероприятий:
/// бизнес-логика здесь, доступ к данным — в репозиториях. Бронь можно создать
/// только для существующего мероприятия; место резервируется в критической секции,
/// что исключает овербукинг при конкурентных запросах. Время создания и обработки
/// берётся из TimeProvider.
/// </summary>
public class BookingService : IBookingService
{
    /// <summary>
    /// Критическая секция «резервирование места + создание брони» и симметричное
    /// «отклонение + возврат места». Static: сервис scoped, а синхронизировать нужно
    /// все экземпляры (в том числе параллельные scope из фонового сервиса и тестов).
    /// SemaphoreSlim вместо lock — внутри секции есть await.
    /// </summary>
    private static readonly SemaphoreSlim BookingLock = new(1, 1);

    private readonly IBookingRepository _bookings;
    private readonly IEventRepository _events;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    /// <summary>Создаёт сервис броней поверх репозиториев.</summary>
    public BookingService(
        IBookingRepository bookingRepository,
        IEventRepository eventRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _bookings = bookingRepository;
        _events = eventRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        await BookingLock.WaitAsync(cancellationToken);
        try
        {
            var existingEvent = await _events.FindTrackedAsync(eventId, cancellationToken)
                ?? throw new NotFoundException($"Мероприятие с id '{eventId}' не найдено.");

            if (!existingEvent.TryReserveSeats())
            {
                throw new NoAvailableSeatsException();
            }

            var booking = Booking.CreatePending(eventId, _timeProvider.GetUtcNow().UtcDateTime);
            await _bookings.AddAsync(booking, cancellationToken);

            // Одна фиксация сохраняет и новую бронь, и уменьшенное AvailableSeats события.
            await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var booking = await _bookings.FindAsync(bookingId, cancellationToken);

        return booking ?? throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");
    }

    /// <inheritdoc />
    public Task<IReadOnlyCollection<Booking>> GetPendingBookingsAsync(
        CancellationToken cancellationToken = default) =>
        _bookings.FindPendingAsync(cancellationToken);

    /// <inheritdoc />
    public async Task ConfirmBookingAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await _bookings.FindTrackedAsync(bookingId, cancellationToken)
            ?? throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");

        // Уже обработанная бронь пропускается: фоновый сервис мог подобрать её повторно.
        if (booking.Status == BookingStatus.Pending)
        {
            booking.Confirm(_timeProvider.GetUtcNow().UtcDateTime);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task RejectBookingAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        await BookingLock.WaitAsync(cancellationToken);
        try
        {
            var booking = await _bookings.FindTrackedAsync(bookingId, cancellationToken)
                ?? throw new NotFoundException($"Бронь с id '{bookingId}' не найдена.");

            if (booking.Status != BookingStatus.Pending)
            {
                return;
            }

            booking.Reject(_timeProvider.GetUtcNow().UtcDateTime);

            // Зарезервированное место возвращается в пул, если событие ещё существует.
            var existingEvent = await _events.FindTrackedAsync(booking.EventId, cancellationToken);

            if (existingEvent is not null)
            {
                existingEvent.ReleaseSeats();
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            BookingLock.Release();
        }
    }
}
