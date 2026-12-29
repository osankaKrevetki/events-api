using EventsApi.Domain;

namespace EventsApi.Application.Dtos;

/// <summary>
/// Бронь в ответе API.
/// </summary>
public record BookingResponse
{
    /// <summary>Идентификатор брони.</summary>
    public required Guid Id { get; init; }

    /// <summary>Идентификатор мероприятия, к которому относится бронь.</summary>
    public required Guid EventId { get; init; }

    /// <summary>Статус брони: Pending, Confirmed или Rejected.</summary>
    public required BookingStatus Status { get; init; }

    /// <summary>Дата и время создания брони.</summary>
    public required DateTime CreatedAt { get; init; }

    /// <summary>Дата и время обработки брони; null, пока бронь в статусе Pending.</summary>
    public DateTime? ProcessedAt { get; init; }
}
