using EventsApi.Domain.Exceptions;
using EventsApi.Domain;
using EventsApi.Application.Services;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты BookingService: создание, получение, смена статуса и работа с местами.
/// </summary>
public class BookingServiceTests
{
    private static async Task<Guid> CreateEventAsync(IEventService events, int totalSeats = 10) =>
        (await events.CreateAsync(TestEventData.MakeEvent(totalSeats: totalSeats))).Id;

    [Fact]
    public async Task CreateBooking_ForExistingEvent_ReturnsPendingBooking()
    {
        // Arrange
        var createdAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        using var test = new TestScope(new FixedTimeProvider(createdAt));
        var eventId = await CreateEventAsync(test.Events);

        // Act
        var booking = await test.Bookings.CreateBookingAsync(eventId);

        // Assert
        booking.Id.Should().NotBeEmpty();
        booking.EventId.Should().Be(eventId);
        booking.Status.Should().Be(BookingStatus.Pending);
        booking.CreatedAt.Should().Be(createdAt);
        booking.ProcessedAt.Should().BeNull();
    }

    [Fact]
    public async Task CreateBooking_MultipleBookings_HaveUniqueIds()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events);

        // Act
        var first = await test.Bookings.CreateBookingAsync(eventId);
        var second = await test.Bookings.CreateBookingAsync(eventId);

        // Assert
        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public async Task GetBookingById_ReturnsCreatedBooking()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events);
        var created = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        var found = await test.Bookings.GetBookingByIdAsync(created.Id);

        // Assert
        // Навигация Event исключена: EF заполняет её фиксацией связей.
        found.Should().BeEquivalentTo(created, options => options.Excluding(b => b.Event));
    }

    [Fact]
    public async Task GetBookingById_AfterConfirm_ReflectsStatusChange()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events);
        var created = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        await test.Bookings.ConfirmBookingAsync(created.Id);
        var found = await test.Bookings.GetBookingByIdAsync(created.Id);

        // Assert
        found.Status.Should().Be(BookingStatus.Confirmed);
        found.ProcessedAt.Should().NotBeNull();
        found.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetBookingById_AfterReject_ReflectsStatusChange()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events);
        var created = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        await test.Bookings.RejectBookingAsync(created.Id);
        var found = await test.Bookings.GetBookingByIdAsync(created.Id);

        // Assert
        found.Status.Should().Be(BookingStatus.Rejected);
        found.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetPendingBookings_ReturnsOnlyPendingBookings()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events);
        var toConfirm = await test.Bookings.CreateBookingAsync(eventId);
        var toReject = await test.Bookings.CreateBookingAsync(eventId);
        var staysPending = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        await test.Bookings.ConfirmBookingAsync(toConfirm.Id);
        await test.Bookings.RejectBookingAsync(toReject.Id);
        var pending = await test.Bookings.GetPendingBookingsAsync();

        // Assert
        pending.Select(b => b.Id).Should().Equal(staysPending.Id);
    }

    [Fact]
    public async Task CreateBooking_UnknownEvent_ThrowsNotFoundException()
    {
        // Arrange
        using var test = new TestScope();

        // Act
        var act = () => test.Bookings.CreateBookingAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдено*");
    }

    [Fact]
    public async Task CreateBooking_AfterEventDeleted_ThrowsNotFoundException()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events);

        // Act
        await test.Events.DeleteAsync(eventId);
        var act = () => test.Bookings.CreateBookingAsync(eventId);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдено*");
    }

    [Fact]
    public async Task GetBookingById_UnknownId_ThrowsNotFoundException()
    {
        // Arrange
        using var test = new TestScope();

        // Act
        var act = () => test.Bookings.GetBookingByIdAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдена*");
    }

    [Fact]
    public async Task CreateBooking_DecreasesAvailableSeats()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events, totalSeats: 5);

        // Act
        await test.Bookings.CreateBookingAsync(eventId);

        // Assert
        (await test.Events.GetByIdAsync(eventId)).AvailableSeats.Should().Be(4);
    }

    [Fact]
    public async Task CreateBooking_MultipleBookingsUpToLimit_AllSucceedWithUniqueIds()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events, totalSeats: 3);

        // Act
        var first = await test.Bookings.CreateBookingAsync(eventId);
        var second = await test.Bookings.CreateBookingAsync(eventId);
        var third = await test.Bookings.CreateBookingAsync(eventId);

        // Assert
        new[] { first.Id, second.Id, third.Id }.Should().OnlyHaveUniqueItems();
        (await test.Events.GetByIdAsync(eventId)).AvailableSeats.Should().Be(0);
    }

    [Fact]
    public async Task CreateBooking_SeatsExhausted_ThrowsNoAvailableSeatsException()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events, totalSeats: 1);
        await test.Bookings.CreateBookingAsync(eventId);

        // Act
        var act = () => test.Bookings.CreateBookingAsync(eventId);

        // Assert
        await act.Should().ThrowAsync<NoAvailableSeatsException>()
            .WithMessage(NoAvailableSeatsException.DefaultMessage);
    }

    [Fact]
    public async Task RejectBooking_ReleasesSeatAndAllowsNewBooking()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events, totalSeats: 1);
        var created = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        await test.Bookings.RejectBookingAsync(created.Id);
        var replacement = await test.Bookings.CreateBookingAsync(eventId);

        // Assert
        (await test.Events.GetByIdAsync(eventId)).AvailableSeats.Should().Be(0);
        (await test.Bookings.GetBookingByIdAsync(created.Id)).Status.Should().Be(BookingStatus.Rejected);
        replacement.Id.Should().NotBe(created.Id);
    }

    [Fact]
    public async Task DeleteEvent_CascadesItsBookings()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = await CreateEventAsync(test.Events, totalSeats: 1);
        var created = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        await test.Events.DeleteAsync(eventId);

        // Assert — FK ON DELETE CASCADE: брони удаляются вместе с мероприятием
        var act = () => test.Bookings.GetBookingByIdAsync(created.Id);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ConfirmBooking_FillsProcessedAtFromTimeProvider()
    {
        // Arrange
        var createdAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var time = new FixedTimeProvider(createdAt);
        using var test = new TestScope(time);
        var eventId = await CreateEventAsync(test.Events);
        var created = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        time.Advance(TimeSpan.FromMinutes(5));
        await test.Bookings.ConfirmBookingAsync(created.Id);

        // Assert
        var found = await test.Bookings.GetBookingByIdAsync(created.Id);
        found.Status.Should().Be(BookingStatus.Confirmed);
        found.ProcessedAt.Should().Be(createdAt.AddMinutes(5));
    }

    [Fact]
    public async Task ConfirmBooking_AlreadyRejectedBooking_IsIgnored()
    {
        // Arrange
        var createdAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var time = new FixedTimeProvider(createdAt);
        using var test = new TestScope(time);
        var eventId = await CreateEventAsync(test.Events);
        var created = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        await test.Bookings.RejectBookingAsync(created.Id);
        time.Advance(TimeSpan.FromMinutes(5));
        await test.Bookings.ConfirmBookingAsync(created.Id);

        // Assert
        var found = await test.Bookings.GetBookingByIdAsync(created.Id);
        found.Status.Should().Be(BookingStatus.Rejected);
        found.ProcessedAt.Should().Be(createdAt, "повторная обработка не меняет уже обработанную бронь");
    }

    [Fact]
    public async Task RejectBooking_AlreadyConfirmedBooking_IsIgnored()
    {
        // Arrange
        var createdAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var time = new FixedTimeProvider(createdAt);
        using var test = new TestScope(time);
        var eventId = await CreateEventAsync(test.Events);
        var created = await test.Bookings.CreateBookingAsync(eventId);

        // Act
        await test.Bookings.ConfirmBookingAsync(created.Id);
        time.Advance(TimeSpan.FromMinutes(5));
        await test.Bookings.RejectBookingAsync(created.Id);

        // Assert
        var found = await test.Bookings.GetBookingByIdAsync(created.Id);
        found.Status.Should().Be(BookingStatus.Confirmed);
        found.ProcessedAt.Should().Be(createdAt);
    }
}
