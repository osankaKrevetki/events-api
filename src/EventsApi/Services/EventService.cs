using EventsApi.DataAccess;
using EventsApi.DataAccess.Repositories;
using EventsApi.Dtos;
using EventsApi.Exceptions;
using EventsApi.Models;

namespace EventsApi.Services;

/// <summary>
/// Реализация IEventService поверх репозитория мероприятий: бизнес-логика
/// (валидация, правила полей) здесь, доступ к данным — в IEventRepository.
/// Изменения фиксируются через IUnitOfWork — сервис не касается DbContext.
/// </summary>
public class EventService : IEventService
{
    private readonly IEventRepository _events;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Создаёт сервис мероприятий.</summary>
    public EventService(IEventRepository eventRepository, IUnitOfWork unitOfWork)
    {
        _events = eventRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public Task<PaginatedResult<Event>> GetEventsAsync(
        EventQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            throw new ValidationException("Параметр page должен быть не меньше 1.");
        }

        if (query.PageSize < 1 || query.PageSize > EventQuery.MaxPageSize)
        {
            throw new ValidationException($"Параметр pageSize должен быть от 1 до {EventQuery.MaxPageSize}.");
        }

        // Контракт API переводится в параметры выборки слоя данных.
        return _events.GetPageAsync(new EventPageQuery
        {
            Title = query.Title,
            From = query.From,
            To = query.To,
            Page = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Event> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var found = await _events.FindAsync(id, cancellationToken);

        return found ?? throw new NotFoundException($"Мероприятие с id '{id}' не найдено.");
    }

    /// <inheritdoc />
    public async Task<Event> CreateAsync(
        Event newEvent, CancellationToken cancellationToken = default)
    {
        Validate(newEvent);

        newEvent.Id = Guid.NewGuid();

        await _events.AddAsync(newEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return newEvent;
    }

    /// <inheritdoc />
    public async Task<Event> UpdateAsync(
        Guid id, Event updatedEvent, CancellationToken cancellationToken = default)
    {
        var existing = await _events.FindTrackedAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Мероприятие с id '{id}' не найдено.");

        Validate(updatedEvent);

        // Занятые брони места сохраняются: при изменении TotalSeats
        // AvailableSeats пересчитывается, а не сбрасывается.
        var bookedSeats = existing.TotalSeats - existing.AvailableSeats;

        existing.Title = updatedEvent.Title;
        existing.Description = updatedEvent.Description;
        existing.StartAt = updatedEvent.StartAt;
        existing.EndAt = updatedEvent.EndAt;
        existing.TotalSeats = updatedEvent.TotalSeats;
        existing.AvailableSeats = Math.Max(0, updatedEvent.TotalSeats - bookedSeats);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return existing;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existing = await _events.FindTrackedAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Мероприятие с id '{id}' не найдено.");

        _events.Remove(existing);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> TryReserveSeatsAsync(
        Guid eventId, int count = 1, CancellationToken cancellationToken = default)
    {
        var existing = await _events.FindTrackedAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Мероприятие с id '{eventId}' не найдено.");

        if (!existing.TryReserveSeats(count))
        {
            return false;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task ReleaseSeatsAsync(
        Guid eventId, int count = 1, CancellationToken cancellationToken = default)
    {
        var existing = await _events.FindTrackedAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Мероприятие с id '{eventId}' не найдено.");

        existing.ReleaseSeats(count);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void Validate(Event model)
    {
        var titleError = EventValidation.GetTitleError(model.Title);
        if (titleError is not null)
        {
            throw new ValidationException(titleError);
        }

        if (!EventValidation.IsEndAfterStart(model.StartAt, model.EndAt))
        {
            throw new ValidationException(EventValidation.EndBeforeStartMessage);
        }

        if (!EventValidation.IsValidTotalSeats(model.TotalSeats))
        {
            throw new ValidationException(EventValidation.TotalSeatsInvalidMessage);
        }
    }
}
