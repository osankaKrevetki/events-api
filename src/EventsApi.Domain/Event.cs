namespace EventsApi.Domain;

/// <summary>
/// Мероприятие. Правила изменений инкапсулированы в самом классе:
/// свойства меняются только доменными методами, поэтому обойти валидацию
/// и пересчёт мест извне нельзя.
/// </summary>
public class Event
{
    /// <summary>Конструктор без параметров для материализации сущности слоем хранения.</summary>
    private Event()
    {
    }

    /// <summary>Уникальный идентификатор.</summary>
    public Guid Id { get; private set; }

    /// <summary>Название.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Описание.</summary>
    public string? Description { get; private set; }

    /// <summary>Дата и время начала.</summary>
    public DateTime StartAt { get; private set; }

    /// <summary>Дата и время окончания.</summary>
    public DateTime EndAt { get; private set; }

    /// <summary>Общее количество мест; должно быть больше нуля.</summary>
    public int TotalSeats { get; private set; }

    /// <summary>Текущее количество свободных мест; при создании равно <see cref="TotalSeats"/>.</summary>
    public int AvailableSeats { get; private set; }

    /// <summary>Брони на мероприятие.</summary>
    public ICollection<Booking> Bookings { get; private set; } = new List<Booking>();

    /// <summary>Создаёт новое мероприятие с уникальным Id и полным пулом мест.</summary>
    public static Event Create(
        string title,
        DateTime startAt,
        DateTime endAt,
        int totalSeats,
        string? description = null) => new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            StartAt = startAt,
            EndAt = endAt,
            TotalSeats = totalSeats,
            AvailableSeats = totalSeats
        };

    /// <summary>
    /// Полностью обновляет данные мероприятия. Занятые брони места сохраняются:
    /// при изменении <see cref="TotalSeats"/> свободные места пересчитываются
    /// от новой ёмкости минус число занятых, но не становятся отрицательными.
    /// </summary>
    public void Update(
        string title,
        DateTime startAt,
        DateTime endAt,
        int totalSeats,
        string? description = null)
    {
        var bookedSeats = TotalSeats - AvailableSeats;

        Title = title;
        Description = description;
        StartAt = startAt;
        EndAt = endAt;
        TotalSeats = totalSeats;
        AvailableSeats = Math.Max(0, totalSeats - bookedSeats);
    }

    /// <summary>
    /// Резервирует <paramref name="count"/> мест, уменьшая <see cref="AvailableSeats"/>.
    /// </summary>
    /// <returns><c>false</c>, если свободных мест недостаточно.</returns>
    public bool TryReserveSeats(int count = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        if (AvailableSeats < count)
        {
            return false;
        }

        AvailableSeats -= count;
        return true;
    }

    /// <summary>
    /// Возвращает <paramref name="count"/> мест в пул (например, при отклонении брони);
    /// <see cref="AvailableSeats"/> не превышает <see cref="TotalSeats"/>.
    /// </summary>
    public void ReleaseSeats(int count = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        AvailableSeats = Math.Min(TotalSeats, AvailableSeats + count);
    }
}
