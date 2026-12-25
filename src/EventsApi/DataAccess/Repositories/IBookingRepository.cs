using EventsApi.Models;

namespace EventsApi.DataAccess.Repositories;

/// <summary>
/// Доступ к данным броней. Реализации не содержат бизнес-логики;
/// изменения фиксируются вызывающим кодом через <see cref="IUnitOfWork"/>.
/// </summary>
public interface IBookingRepository
{
    /// <summary>Возвращает бронь без отслеживания (для чтения) или <c>null</c>.</summary>
    Task<Booking?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Возвращает отслеживаемую бронь (для изменений) или <c>null</c>.</summary>
    Task<Booking?> FindTrackedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Возвращает все брони в статусе Pending.</summary>
    Task<IReadOnlyCollection<Booking>> FindPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Добавляет бронь в контекст; фиксация — через IUnitOfWork.</summary>
    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);
}
