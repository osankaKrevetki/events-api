using EventsApi.Services;

namespace EventsApi.Tests;

/// <summary>
/// Фабрики сервисов броней с предзаполненными данными.
/// </summary>
internal static class BookingTestData
{
    /// <summary>Сервис броней + сервис мероприятий с одним созданным мероприятием.</summary>
    public static (BookingService Bookings, EventService Events, Guid EventId) CreateWithEvent(
        string eventTitle = "Мероприятие",
        TimeProvider? timeProvider = null)
    {
        var events = new EventService();
        var eventId = events.Create(TestEventData.MakeEvent(eventTitle)).Id;
        return (new BookingService(events, timeProvider ?? TimeProvider.System), events, eventId);
    }
}
