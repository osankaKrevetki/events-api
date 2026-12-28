using EventsApi.Domain;

namespace EventsApi.Application.Ports;

/// <summary>
/// Порт доступа к данным броней. Определяется в Application,
/// реализуется слоем Infrastructure.
/// </summary>
public interface IBookingRepository
{
    /// <summary>Возвращает бронь без отслеживания (для чтения) или <c>null</c>.</summary>
    Task<Booking?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Возвращает отслеживаемую бронь (для изменений) или <c>null</c>.</summary>
    Task<Booking?> FindTrackedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Возвращает все брони в статусе Pending.</summary>
    Task<IReadOnlyCollection<Booking>> FindPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Добавляет бронь; фиксация — через <see cref="IUnitOfWork"/>.</summary>
    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);
}
