namespace EventsApi.Models;

/// <summary>
/// Бронь на мероприятие. Неизменяемая модель: смена статуса оформляется созданием новой записи —
/// методами <see cref="Confirm"/> и <see cref="Reject"/>.
/// </summary>
public record Booking
{
    /// <summary>Уникальный идентификатор брони.</summary>
    public Guid Id { get; init; }

    /// <summary>Идентификатор мероприятия, к которому относится бронь.</summary>
    public Guid EventId { get; init; }

    /// <summary>Текущий статус брони.</summary>
    public BookingStatus Status { get; init; }

    /// <summary>Дата и время создания брони (UTC).</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>Дата и время обработки брони (UTC); заполнено после смены статуса из Pending.</summary>
    public DateTime? ProcessedAt { get; init; }

    /// <summary>Создаёт новую бронь в статусе Pending с уникальным Id.</summary>
    public static Booking CreatePending(Guid eventId, DateTime createdAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        EventId = eventId,
        Status = BookingStatus.Pending,
        CreatedAt = createdAtUtc
    };

    /// <summary>
    /// Возвращает подтверждённую копию брони с заполненным ProcessedAt.
    /// Смена статуса возможна только из Pending.
    /// </summary>
    /// <exception cref="InvalidOperationException">Бронь уже обработана.</exception>
    public Booking Confirm(DateTime processedAtUtc)
    {
        ThrowIfAlreadyProcessed();
        return this with
        {
            Status = BookingStatus.Confirmed,
            ProcessedAt = processedAtUtc
        };
    }

    /// <summary>
    /// Возвращает отклонённую копию брони с заполненным ProcessedAt.
    /// Смена статуса возможна только из Pending.
    /// </summary>
    /// <exception cref="InvalidOperationException">Бронь уже обработана.</exception>
    public Booking Reject(DateTime processedAtUtc)
    {
        ThrowIfAlreadyProcessed();
        return this with
        {
            Status = BookingStatus.Rejected,
            ProcessedAt = processedAtUtc
        };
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
