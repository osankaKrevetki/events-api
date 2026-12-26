using EventsApi.Models;

namespace EventsApi.IntegrationTests;

/// <summary>
/// Заготовки мероприятий и броней с фиксированными датами (UTC).
/// </summary>
internal static class TestData
{
    public static readonly DateTime Jan10 = new(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Jan12 = new(2026, 1, 12, 18, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Feb1 = new(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Feb3 = new(2026, 2, 3, 18, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Mar5 = new(2026, 3, 5, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Mar6 = new(2026, 3, 6, 15, 0, 0, DateTimeKind.Utc);

    public static Event MakeEvent(
        string title = "Мероприятие",
        DateTime? start = null,
        DateTime? end = null,
        int totalSeats = 100,
        string? description = null) =>
        Event.Create(title, start ?? Jan10, end ?? Jan12, totalSeats, description);

    /// <summary>DotNet Conf: 10–12 января.</summary>
    public static Event DotNetConf() =>
        Event.Create("DotNet Conf", Jan10, Jan12, 100, "Конференция по .NET");

    /// <summary>Python Meetup: 1–3 февраля.</summary>
    public static Event PythonMeetup() =>
        Event.Create("Python Meetup", Feb1, Feb3, 100);

    /// <summary>dotnet party: 5–6 марта.</summary>
    public static Event DotNetParty() =>
        Event.Create("dotnet party", Mar5, Mar6, 100);
}
