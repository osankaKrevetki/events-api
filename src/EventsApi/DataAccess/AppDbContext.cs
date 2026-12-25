using EventsApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EventsApi.DataAccess;

/// <summary>
/// Контекст базы данных: DbSet мероприятий и броней.
/// Маппинг сущностей в таблицы настраивается конфигурациями из сборки — см. Configurations.
/// </summary>
public sealed class AppDbContext : DbContext
{
    /// <summary>Создаёт контекст с настройками подключения.</summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    /// <summary>Мероприятия.</summary>
    public DbSet<Event> Events => Set<Event>();

    /// <summary>Брони.</summary>
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
