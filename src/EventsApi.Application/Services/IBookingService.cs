using EventsApi.Domain;
using EventsApi.Domain.Exceptions;

namespace EventsApi.Application.Services;

/// <summary>
/// Use case'ы работы с бронями на мероприятия.
/// </summary>
public interface IBookingService
{
    /// <summary>
    /// Создаёт бронь в статусе Pending для указанного мероприятия, атомарно резервируя место.
    /// </summary>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    /// <exception cref="NoAvailableSeatsException">Свободных мест не осталось (409 на уровне API).</exception>
    Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default);

    /// <summary>Возвращает бронь по идентификатору.</summary>
    /// <exception cref="NotFoundException">Бронь не найдена.</exception>
    Task<Booking> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken = default);

    /// <summary>Возвращает брони в статусе Pending — источник работы для фоновой обработки.</summary>
    Task<IReadOnlyCollection<Booking>> GetPendingBookingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Переводит бронь в статус Confirmed и заполняет ProcessedAt.</summary>
    /// <exception cref="NotFoundException">Бронь не найдена.</exception>
    Task ConfirmBookingAsync(Guid bookingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Переводит Pending-бронь в статус Rejected и возвращает зарезервированное место в пул,
    /// если событие ещё существует.
    /// </summary>
    /// <exception cref="NotFoundException">Бронь не найдена.</exception>
    Task RejectBookingAsync(Guid bookingId, CancellationToken cancellationToken = default);
}
