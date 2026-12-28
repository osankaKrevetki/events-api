using EventsApi.Application.Ports;
using EventsApi.Application.Services;
using EventsApi.Infrastructure.Persistence;
using EventsApi.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventsApi.Tests;

/// <summary>
/// Тестовый окружение: InMemory-база EF Core с уникальным именем на экземпляр
/// (xUnit создаёт класс заново на каждый тест) и scope для scoped-сервисов.
/// </summary>
internal sealed class TestScope : IDisposable
{
    public TestScope(TimeProvider? timeProvider = null)
    {
        // Имя базы вынесено в переменную: Guid прямо в лямбде дал бы
        // каждому scope свою базу, и данные не были бы общими.
        var databaseName = Guid.NewGuid().ToString();

        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddSingleton(timeProvider ?? TimeProvider.System);
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBookingService, BookingService>();

        Provider = services.BuildServiceProvider();
        Scope = Provider.CreateScope();
    }

    /// <summary>Корневой провайдер; используется для создания scope'ов конкурентных запросов.</summary>
    public ServiceProvider Provider { get; }

    /// <summary>Scope текущего теста; сервисы внутри разделяют один DbContext.</summary>
    public IServiceScope Scope { get; }

    public IEventService Events => Scope.ServiceProvider.GetRequiredService<IEventService>();

    public IBookingService Bookings => Scope.ServiceProvider.GetRequiredService<IBookingService>();

    public void Dispose()
    {
        Scope.Dispose();
        Provider.Dispose();
    }
}
