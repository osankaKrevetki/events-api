using EventsApi.Dtos;
using EventsApi.Models;

namespace EventsApi.DataAccess.Repositories;

/// <summary>
/// Доступ к данным мероприятий. Реализации не содержат бизнес-логики;
/// изменения фиксируются вызывающим кодом через <see cref="IUnitOfWork"/>.
/// </summary>
public interface IEventRepository
{
    /// <summary>Возвращает мероприятие без отслеживания (для чтения) или <c>null</c>.</summary>
    Task<Event?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Возвращает отслеживаемое мероприятие (для изменений) или <c>null</c>.</summary>
    Task<Event?> FindTrackedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Возвращает страницу мероприятий по фильтрам и пагинации из запроса.</summary>
    Task<PaginatedResult<Event>> GetPageAsync(EventQuery query, CancellationToken cancellationToken = default);

    /// <summary>Добавляет мероприятие в контекст; фиксация — через IUnitOfWork.</summary>
    Task AddAsync(Event newEvent, CancellationToken cancellationToken = default);

    /// <summary>Удаляет отслеживаемое мероприятие; фиксация — через IUnitOfWork.</summary>
    void Remove(Event trackedEvent);
}
