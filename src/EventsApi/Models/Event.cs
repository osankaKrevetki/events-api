namespace EventsApi.Models;

/// <summary>
/// Мероприятие. Неизменяемая модель: изменения оформляются созданием новой записи (выражение with),
/// поэтому наружу можно безопасно отдавать ссылки на хранимые объекты.
/// </summary>
public record Event
{
    /// <summary>Уникальный идентификатор.</summary>
    public Guid Id { get; init; }

    /// <summary>Название.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Описание.</summary>
    public string? Description { get; init; }

    /// <summary>Дата и время начала.</summary>
    public DateTime StartAt { get; init; }

    /// <summary>Дата и время окончания.</summary>
    public DateTime EndAt { get; init; }

    /// <summary>Общее количество мест; должно быть больше нуля.</summary>
    public int TotalSeats { get; init; }

    /// <summary>Текущее количество свободных мест; при создании равно <see cref="TotalSeats"/>.</summary>
    public int AvailableSeats { get; init; }

    /// <summary>
    /// Резервирует <paramref name="count"/> мест, возвращая событие с уменьшенным
    /// <see cref="AvailableSeats"/>, или <c>null</c>, если свободных мест недостаточно.
    /// </summary>
    public Event? TryReserveSeats(int count = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        return AvailableSeats >= count
            ? this with { AvailableSeats = AvailableSeats - count }
            : null;
    }

    /// <summary>
    /// Возвращает <paramref name="count"/> мест в пул (например, при отклонении брони);
    /// <see cref="AvailableSeats"/> не превышает <see cref="TotalSeats"/>.
    /// </summary>
    public Event ReleaseSeats(int count = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        return this with { AvailableSeats = Math.Min(TotalSeats, AvailableSeats + count) };
    }
}
