using EventsApi.Application.Ports;
using EventsApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EventsApi.Infrastructure.Persistence;

/// <summary>
/// Контекст базы данных: DbSet мероприятий и броней.
/// Маппинг сущностей в таблицы настраивается конфигурациями из сборки — см. Configurations.
/// Реализует IUnitOfWork: use case'ы фиксируют изменения через интерфейс, не касаясь DbContext.
/// </summary>
public sealed class AppDbContext : DbContext, IUnitOfWork
{
    /// <summary>Создаёт контекст с настройками подключения.</summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    /// <summary>Мероприятия.</summary>
    public DbSet<Event> Events => Set<Event>();

    /// <summary>Брони.</summary>
    public DbSet<Booking> Bookings => Set<Booking>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
