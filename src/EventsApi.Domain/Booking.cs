namespace EventsApi.Domain;

/// <summary>
/// Бронь на мероприятие. Смена статуса возможна только из Pending —
/// повторная обработка уже обработанной брони запрещена.
/// </summary>
public class Booking
{
    /// <summary>Конструктор без параметров для материализации сущности слоем хранения.</summary>
    private Booking()
    {
    }

    /// <summary>Уникальный идентификатор брони.</summary>
    public Guid Id { get; set; }

    /// <summary>Идентификатор мероприятия, к которому относится бронь.</summary>
    public Guid EventId { get; set; }

    /// <summary>Текущий статус брони.</summary>
    public BookingStatus Status { get; set; }

    /// <summary>Дата и время создания брони (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Дата и время обработки брони (UTC); заполнено после смены статуса из Pending.</summary>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>Мероприятие, к которому относится бронь.</summary>
    public Event? Event { get; set; }

    /// <summary>Создаёт новую бронь в статусе Pending с уникальным Id.</summary>
    public static Booking CreatePending(Guid eventId, DateTime createdAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        EventId = eventId,
        Status = BookingStatus.Pending,
        CreatedAt = createdAtUtc
    };

    /// <summary>
    /// Переводит бронь в статус Confirmed и заполняет ProcessedAt.
    /// Смена статуса возможна только из Pending.
    /// </summary>
    /// <exception cref="InvalidOperationException">Бронь уже обработана.</exception>
    public void Confirm(DateTime processedAtUtc)
    {
        ThrowIfAlreadyProcessed();
        Status = BookingStatus.Confirmed;
        ProcessedAt = processedAtUtc;
    }

    /// <summary>
    /// Переводит бронь в статус Rejected и заполняет ProcessedAt.
    /// Смена статуса возможна только из Pending.
    /// </summary>
    /// <exception cref="InvalidOperationException">Бронь уже обработана.</exception>
    public void Reject(DateTime processedAtUtc)
    {
        ThrowIfAlreadyProcessed();
        Status = BookingStatus.Rejected;
        ProcessedAt = processedAtUtc;
    }

    private void ThrowIfAlreadyProcessed()
    {
        if (Status != BookingStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Бронь '{Id}' уже обработана (статус {Status}); повторная смена статуса запрещена.");
        }
    }
}
