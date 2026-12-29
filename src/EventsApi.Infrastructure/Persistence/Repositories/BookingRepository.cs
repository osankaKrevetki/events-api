using EventsApi.Application.Ports;
using EventsApi.Domain;
using EventsApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventsApi.Infrastructure.Persistence.Repositories;

/// <summary>
/// Реализация порта репозитория броней поверх AppDbContext: только доступ к данным.
/// </summary>
public sealed class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _context;

    /// <summary>Создаёт репозиторий.</summary>
    public BookingRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Booking?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Bookings.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Booking?> FindTrackedAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Bookings
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<Booking>> FindPendingAsync(
        CancellationToken cancellationToken = default)
    {
        var pending = await _context.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Pending)
            .ToListAsync(cancellationToken);

        return pending;
    }

    /// <inheritdoc />
    public Task AddAsync(Booking booking, CancellationToken cancellationToken = default) =>
        _context.Bookings.AddAsync(booking, cancellationToken).AsTask();
}
