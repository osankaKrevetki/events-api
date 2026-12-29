using EventsApi.Domain;

namespace EventsApi.Application.Dtos;

/// <summary>
/// Маппинг брони в DTO ответа.
/// </summary>
public static class BookingMappings
{
    /// <summary>Собирает ответ API из доменной модели брони.</summary>
    public static BookingResponse ToResponse(this Booking booking) => new()
    {
        Id = booking.Id,
        EventId = booking.EventId,
        Status = booking.Status,
        CreatedAt = booking.CreatedAt,
        ProcessedAt = booking.ProcessedAt
    };
}
