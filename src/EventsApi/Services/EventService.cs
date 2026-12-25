using EventsApi.DataAccess;
using EventsApi.Dtos;
using EventsApi.Exceptions;
using EventsApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EventsApi.Services;

/// <summary>
/// Реализация IEventService поверх AppDbContext: все операции работают с БД,
/// чтение — без отслеживания (AsNoTracking), изменение — через SaveChangesAsync.
/// </summary>
public class EventService : IEventService
{
    private readonly AppDbContext _context;

    /// <summary>Создаёт сервис мероприятий.</summary>
    public EventService(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<PaginatedResult<Event>> GetEventsAsync(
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

        IQueryable<Event> filtered = _context.Events.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Title))
        {
            // ToUpper вместо OrdinalIgnoreCase: сравнение должно транслироваться
            // и в SQL (PostgreSQL), и в InMemory-провайдер тестов.
            var title = query.Title.Trim().ToUpperInvariant();
            filtered = filtered.Where(e => e.Title.ToUpper().Contains(title));
        }

        if (query.From.HasValue)
        {
            var from = EventValidation.AsUtc(query.From.Value);
            filtered = filtered.Where(e => e.StartAt >= from);
        }

        if (query.To.HasValue)
        {
            var to = EventValidation.AsUtc(query.To.Value);
            filtered = filtered.Where(e => e.EndAt <= to);
        }

        var totalCount = await filtered.CountAsync(cancellationToken);

        var items = await filtered
            .OrderBy(e => e.StartAt)
            .ThenBy(e => e.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult<Event>
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    /// <inheritdoc />
    public async Task<Event> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var found = await _context.Events.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        return found ?? throw new NotFoundException($"Мероприятие с id '{id}' не найдено.");
    }

    /// <inheritdoc />
    public async Task<Event> CreateAsync(
        Event newEvent, CancellationToken cancellationToken = default)
    {
        Validate(newEvent);

        newEvent.Id = Guid.NewGuid();

        _context.Events.Add(newEvent);
        await _context.SaveChangesAsync(cancellationToken);

        return newEvent;
    }

    /// <inheritdoc />
    public async Task<Event> UpdateAsync(
        Guid id, Event updatedEvent, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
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

        await _context.SaveChangesAsync(cancellationToken);

        return existing;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Мероприятие с id '{id}' не найдено.");

        _context.Events.Remove(existing);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> TryReserveSeatsAsync(
        Guid eventId, int count = 1, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken)
            ?? throw new NotFoundException($"Мероприятие с id '{eventId}' не найдено.");

        if (!existing.TryReserveSeats(count))
        {
            return false;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task ReleaseSeatsAsync(
        Guid eventId, int count = 1, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken)
            ?? throw new NotFoundException($"Мероприятие с id '{eventId}' не найдено.");

        existing.ReleaseSeats(count);
        await _context.SaveChangesAsync(cancellationToken);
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
