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
    /// Полностью обновляет мероприятие: правила обновления и пересчёта мест — в самом
    /// мероприятии (см. <see cref="Event.Update"/>), здесь только валидация и фиксация.
    /// </summary>
    /// <returns>Обновленное мероприятие</returns>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    /// <exception cref="ValidationException">Некорректные данные мероприятия.</exception>
    Task<Event> UpdateAsync(Guid id, Event updatedEvent, CancellationToken cancellationToken = default);

    /// <summary>Удаляет мероприятие.</summary>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
