using EventsApi.Application.Background;
using EventsApi.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EventsApi.Application;

/// <summary>
/// Регистрация слоя Application: use case'ы, TimeProvider и фоновая обработка броней.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Добавляет службы слоя Application. Слой не знает, чем они реализованы:
    /// репозитории и DbContext регистрируются слоем Infrastructure.
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddSingleton(TimeProvider.System);
        services.AddHostedService<BookingBackgroundService>();

        return services;
    }
}
