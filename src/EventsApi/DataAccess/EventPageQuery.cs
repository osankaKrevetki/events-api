namespace EventsApi.DataAccess;

/// <summary>
/// Параметры выборки страницы мероприятий для репозитория: фильтры и пагинация
/// без зависимости от контракта API. Сервис переводит EventQuery в этот набор.
/// </summary>
public sealed record EventPageQuery
{
    /// <summary>Поиск по названию (частичное совпадение).</summary>
    public string? Title { get; init; }

    /// <summary>События, начинающиеся не раньше указанной даты.</summary>
    public DateTime? From { get; init; }

    /// <summary>События, заканчивающиеся не позже указанной даты.</summary>
    public DateTime? To { get; init; }

    /// <summary>Номер страницы, начиная с 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Количество элементов на странице.</summary>
    public int PageSize { get; init; } = 10;
}
