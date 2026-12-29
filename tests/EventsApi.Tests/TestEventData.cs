using EventsApi.Application.Dtos;
using EventsApi.Domain;

namespace EventsApi.Tests;

/// <summary>
/// Заготовки мероприятий с фиксированными датами и ёмкостью.
/// </summary>
internal static class TestEventData
{
    public static readonly DateTime Jan10 = new(2026, 1, 10, 10, 0, 0);
    public static readonly DateTime Jan12 = new(2026, 1, 12, 18, 0, 0);
    public static readonly DateTime Feb1 = new(2026, 2, 1, 10, 0, 0);
    public static readonly DateTime Feb3 = new(2026, 2, 3, 18, 0, 0);
    public static readonly DateTime Mar5 = new(2026, 3, 5, 12, 0, 0);
    public static readonly DateTime Mar6 = new(2026, 3, 6, 15, 0, 0);

    /// <summary>Мероприятие по умолчанию: валидное, с нейтральными датами.</summary>
    public static Event MakeEvent(
        string title = "Мероприятие",
        DateTime? start = null,
        DateTime? end = null,
        string? description = "Описание",
        int totalSeats = 100) =>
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

    /// <summary>Запрос без фильтров с указанной страницей и размером страницы.</summary>
    public static EventQuery Page(int page = 1, int pageSize = 10) => new()
    {
        Page = page,
        PageSize = pageSize
    };
}
