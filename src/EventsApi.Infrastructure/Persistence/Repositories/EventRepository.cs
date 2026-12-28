using EventsApi.Application.Dtos;
using EventsApi.Application.Ports;
using EventsApi.Domain;
using EventsApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventsApi.Infrastructure.Persistence.Repositories;

/// <summary>
/// Реализация порта репозитория мероприятий поверх AppDbContext: только доступ к данным.
/// </summary>
public sealed class EventRepository : IEventRepository
{
    private readonly AppDbContext _context;

    /// <summary>Создаёт репозиторий.</summary>
    public EventRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Event?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Events.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Event?> FindTrackedAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Events
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<PaginatedResult<Event>> GetPageAsync(
        EventPageQuery query, CancellationToken cancellationToken = default)
    {
        IQueryable<Event> filtered = _context.Events.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Title))
        {
            // ToUpper вместо OrdinalIgnoreCase: сравнение должно транслироваться
            // и в SQL (PostgreSQL), и в InMemory-провайдер юнит-тестов.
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
    public Task AddAsync(Event newEvent, CancellationToken cancellationToken = default) =>
        _context.Events.AddAsync(newEvent, cancellationToken).AsTask();

    /// <inheritdoc />
    public void Remove(Event trackedEvent) => _context.Events.Remove(trackedEvent);
}
