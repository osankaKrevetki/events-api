using EventsApi.Domain;

namespace EventsApi.Application.Ports;

/// <summary>
/// Страница результатов выборки мероприятий для порта репозитория:
/// сами сущности и метаданные пагинации без зависимости от контракта API.
/// </summary>
public sealed record EventPage
{
    /// <summary>Сущности текущей страницы; их количество — число элементов на странице.</summary>
    public required IReadOnlyCollection<Event> Items { get; init; }

    /// <summary>Общее количество сущностей, удовлетворяющих фильтрам (по всем страницам).</summary>
    public int TotalCount { get; init; }

    /// <summary>Номер текущей страницы, начиная с 1.</summary>
    public int Page { get; init; }

    /// <summary>Количество элементов на странице.</summary>
    public int PageSize { get; init; }
}
