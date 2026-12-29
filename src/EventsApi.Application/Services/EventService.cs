using EventsApi.Application.Dtos;
using EventsApi.Application.Ports;
using EventsApi.Domain;
using EventsApi.Domain.Exceptions;

namespace EventsApi.Application.Services;

/// <summary>
/// Use case'ы работы с мероприятиями поверх порта репозитория:
/// бизнес-логика (валидация, правила полей) здесь, доступ к данным — за портом.
/// </summary>
public class EventService : IEventService
{
    private readonly IEventRepository _events;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Создаёт use case работы с мероприятиями.</summary>
    public EventService(IEventRepository eventRepository, IUnitOfWork unitOfWork)
    {
        _events = eventRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<PaginatedResult<Event>> GetEventsAsync(
        EventQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page is < 1 or > EventQuery.MaxPage)
        {
            throw new ValidationException(
                $"Параметр page должен быть от 1 до {EventQuery.MaxPage}.");
        }

        if (query.PageSize < 1 || query.PageSize > EventQuery.MaxPageSize)
        {
            throw new ValidationException($"Параметр pageSize должен быть от 1 до {EventQuery.MaxPageSize}.");
        }

        // Контракт API переводится в параметры выборки порта.
        var page = await _events.GetPageAsync(new EventPageQuery
        {
            Title = query.Title,
            From = query.From,
            To = query.To,
            Page = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);

        return new PaginatedResult<Event>
        {
            Items = page.Items,
            TotalCount = page.TotalCount,
            Page = page.Page,
            PageSize = page.PageSize
        };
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

        // Правила обновления и пересчёта занятых мест — в самой сущности.
        existing.Update(
            updatedEvent.Title,
            updatedEvent.StartAt,
            updatedEvent.EndAt,
            updatedEvent.TotalSeats,
            updatedEvent.Description);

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

    private static void Validate(Event model)
    {
        var titleError = EventValidation.GetTitleError(model.Title);
        if (titleError is not null)
        {
            throw new ValidationException(titleError);
        }

        var descriptionError = EventValidation.GetDescriptionError(model.Description);
        if (descriptionError is not null)
        {
            throw new ValidationException(descriptionError);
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
