using EventsApi.Application.Dtos;
using EventsApi.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventsApi.Controllers;

/// <summary>
/// CRUD-операции над мероприятиями и создание броней.
/// </summary>
[ApiController]
[Route("events")]
[Produces("application/json")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;
    private readonly IBookingService _bookingService;

    /// <summary>Создаёт контроллер.</summary>
    public EventsController(IEventService eventService, IBookingService bookingService)
    {
        _eventService = eventService;
        _bookingService = bookingService;
    }

    /// <summary>
    /// Получить постраничный список мероприятий с фильтрацией.
    /// Фильтры применяются только если переданы и объединяются по логическому И.
    /// </summary>
    /// <param name="title">Поиск по названию (регистронезависимый, частичное совпадение).</param>
    /// <param name="from">События, которые начинаются не раньше указанной даты.</param>
    /// <param name="to">События, которые заканчиваются не позже указанной даты.</param>
    /// <param name="page">Номер страницы, начиная с 1.</param>
    /// <param name="pageSize">Количество элементов на странице, от 1 до 100.</param>
    /// <param name="cancellationToken">Токен отмены запроса.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResult<EventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedResult<EventResponse>>> GetAll(
        [FromQuery] string? title = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int page = EventQuery.DefaultPage,
        [FromQuery] int pageSize = EventQuery.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var query = new EventQuery
        {
            Title = title,
            From = from,
            To = to,
            Page = page,
            PageSize = pageSize
        };

        var result = await _eventService.GetEventsAsync(query, cancellationToken);
        return Ok(result.Map(e => e.ToResponse()));
    }

    /// <summary>Получить мероприятие по идентификатору.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var found = await _eventService.GetByIdAsync(id, cancellationToken);
        return Ok(found.ToResponse());
    }

    /// <summary>Создать мероприятие.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EventResponse>> Create(
        [FromBody] EventRequest request, CancellationToken cancellationToken)
    {
        var created = await _eventService.CreateAsync(request.ToModel(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToResponse());
    }

    /// <summary>
    /// Создать бронь на мероприятие. Быстрый ответ: 202 Accepted со ссылкой на ресурс брони в Location;
    /// сама обработка выполняется фоновым сервисом. Если свободных мест нет — 409 Conflict.
    /// </summary>
    [HttpPost("{id:guid}/book")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<AcceptedAtActionResult> Book(Guid id, CancellationToken cancellationToken)
    {
        var booking = await _bookingService.CreateBookingAsync(id, cancellationToken);

        return AcceptedAtAction(
            nameof(BookingsController.GetById),
            "Bookings",
            new { id = booking.Id },
            booking.ToResponse());
    }

    /// <summary>Полностью обновить мероприятие.</summary>
    [HttpPut("{id:guid}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponse>> Update(
        Guid id, [FromBody] EventRequest request, CancellationToken cancellationToken)
    {
        var updated = await _eventService.UpdateAsync(id, request.ToModel(), cancellationToken);
        return Ok(updated.ToResponse());
    }

    /// <summary>Удалить мероприятие.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _eventService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
