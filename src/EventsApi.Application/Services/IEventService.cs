using EventsApi.Application.Dtos;
using EventsApi.Domain;
using EventsApi.Domain.Exceptions;

namespace EventsApi.Application.Services;

/// <summary>
/// Use case'ы работы с мероприятиями.
/// </summary>
public interface IEventService
{
    /// <summary>
    /// Возвращает страницу мероприятий с учётом фильтрации и пагинации.
    /// Фильтры применяются только если переданы и объединяются по логическому И.
    /// </summary>
    /// <exception cref="ValidationException">Некорректные параметры пагинации.</exception>
    Task<PaginatedResult<Event>> GetEventsAsync(EventQuery query, CancellationToken cancellationToken = default);

    /// <summary>Возвращает мероприятие по идентификатору.</summary>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    Task<Event> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Создаёт мероприятие.</summary>
    /// <exception cref="ValidationException">Некорректные данные мероприятия.</exception>
    Task<Event> CreateAsync(Event newEvent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Полностью обновляет мероприятие
    /// </summary>
    /// <returns>Обновленное мероприятие</returns>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    /// <exception cref="ValidationException">Некорректные данные мероприятия.</exception>
    Task<Event> UpdateAsync(Guid id, Event updatedEvent, CancellationToken cancellationToken = default);

    /// <summary>Удаляет мероприятие.</summary>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Атомарно резервирует <paramref name="count"/> мест мероприятия.
    /// </summary>
    /// <returns><c>true</c>, если места зарезервированы; <c>false</c>, если свободных мест недостаточно.</returns>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    Task<bool> TryReserveSeatsAsync(Guid eventId, int count = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Атомарно возвращает <paramref name="count"/> мест в пул мероприятия
    /// (например, при отклонении брони).
    /// </summary>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    Task ReleaseSeatsAsync(Guid eventId, int count = 1, CancellationToken cancellationToken = default);
}
