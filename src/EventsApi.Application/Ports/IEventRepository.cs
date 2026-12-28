using EventsApi.Domain;

namespace EventsApi.Application.Ports;

/// <summary>
/// Порт доступа к данным мероприятий. Определяется в Application,
/// реализуется слоем Infrastructure; реализации не содержат бизнес-логики.
/// </summary>
public interface IEventRepository
{
    /// <summary>Возвращает мероприятие без отслеживания (для чтения) или <c>null</c>.</summary>
    Task<Event?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Возвращает отслеживаемое мероприятие (для изменений) или <c>null</c>.</summary>
    Task<Event?> FindTrackedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Возвращает страницу мероприятий по параметрам выборки.</summary>
    Task<Application.Dtos.PaginatedResult<Event>> GetPageAsync(
        EventPageQuery query, CancellationToken cancellationToken = default);

    /// <summary>Добавляет мероприятие; фиксация — через <see cref="IUnitOfWork"/>.</summary>
    Task AddAsync(Event newEvent, CancellationToken cancellationToken = default);

    /// <summary>Удаляет отслеживаемое мероприятие; фиксация — через <see cref="IUnitOfWork"/>.</summary>
    void Remove(Event trackedEvent);
}
