using EventsApi.Application.Ports;
using EventsApi.Infrastructure.Persistence;
using EventsApi.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventsApi.Infrastructure;

/// <summary>
/// Регистрация слоя Infrastructure: доступ к PostgreSQL через EF Core.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Подключает Infrastructure: DbContext с Npgsql, реализацию IUnitOfWork
    /// и реализации портов-репозиториев из Application.
    /// </summary>
    /// <param name="services">Коллекция служб.</param>
    /// <param name="connectionString">Строка подключения к PostgreSQL.</param>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();

        // IUnitOfWork реализуется самим контекстом: use case'ы и репозитории
        // в одном scope делят одну транзакцию SaveChangesAsync.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

        return services;
    }
}
