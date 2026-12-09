using EventsApi.Services;

namespace EventsApi.Tests;

/// <summary>
/// Фабрики сервисов броней с предзаполненными данными.
/// </summary>
internal static class BookingTestData
{
    /// <summary>Сервис броней + сервис мероприятий с одним созданным мероприятием заданной ёмкости.</summary>
    public static (BookingService Bookings, EventService Events, Guid EventId) CreateWithEvent(
        string eventTitle = "Мероприятие",
        TimeProvider? timeProvider = null,
        int totalSeats = 10)
    {
        var events = new EventService();
        var eventId = events.Create(TestEventData.MakeEvent(eventTitle, totalSeats: totalSeats)).Id;
        return (new BookingService(events, timeProvider ?? TimeProvider.System), events, eventId);
    }
}
