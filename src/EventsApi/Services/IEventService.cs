using EventsApi.Dtos;
using EventsApi.Exceptions;
using EventsApi.Models;

namespace EventsApi.Services;

/// <summary>
/// Сервис для работы с мероприятиями
/// </summary>
public interface IEventService
{
    /// <summary>
    /// Возвращает страницу мероприятий с учётом фильтрации и пагинации.
    /// Фильтры применяются только если переданы и объединяются по логическому И.
    /// </summary>
    /// <exception cref="ValidationException">Некорректные параметры пагинации.</exception>
    PaginatedResult<Event> GetEvents(EventQuery query);

    /// <summary>Возвращает мероприятие по идентификатору.</summary>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    Event GetById(Guid id);

    /// <summary>Создаёт мероприятие.</summary>
    /// <exception cref="ValidationException">Некорректные данные мероприятия.</exception>
    Event Create(Event newEvent);

    /// <summary>
    /// Полностью обновляет мероприятие
    /// </summary>
    /// <returns>Обновленное мероприятие</returns>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    /// <exception cref="ValidationException">Некорректные данные мероприятия.</exception>
    Event Update(Guid id, Event updatedEvent);

    /// <summary>Удаляет мероприятие.</summary>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    void Delete(Guid id);

    /// <summary>
    /// Атомарно резервирует <paramref name="count"/> мест: под замком проверяет свободные места
    /// и сохраняет событие с уменьшенным AvailableSeats.
    /// </summary>
    /// <returns><c>true</c>, если места зарезервированы; <c>false</c>, если свободных мест недостаточно.</returns>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    bool TryReserveSeats(Guid eventId, int count = 1);

    /// <summary>
    /// Атомарно возвращает <paramref name="count"/> мест в пул события
    /// (например, при отклонении брони).
    /// </summary>
    /// <exception cref="NotFoundException">Мероприятие не найдено.</exception>
    void ReleaseSeats(Guid eventId, int count = 1);
}
