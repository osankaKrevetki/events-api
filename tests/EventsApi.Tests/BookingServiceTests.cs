using EventsApi.Exceptions;
using EventsApi.Models;
using EventsApi.Services;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты BookingService: создание, получение и смена статуса броней.
/// </summary>
public class BookingServiceTests
{
    [Fact]
    public async Task CreateBooking_ForExistingEvent_ReturnsPendingBooking()
    {
        // Arrange
        var createdAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent(timeProvider: new FixedTimeProvider(createdAt));

        // Act
        var booking = await bookings.CreateBookingAsync(eventId);

        // Assert
        booking.Id.Should().NotBeEmpty();
        booking.EventId.Should().Be(eventId);
        booking.Status.Should().Be(BookingStatus.Pending);
        booking.CreatedAt.Should().Be(createdAt);
        booking.ProcessedAt.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmBooking_FillsProcessedAtFromTimeProvider()
    {
        // Arrange
        var createdAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var time = new FixedTimeProvider(createdAt);
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent(timeProvider: time);
        var created = await bookings.CreateBookingAsync(eventId);

        // Act
        time.Advance(TimeSpan.FromMinutes(5));
        await bookings.ConfirmBookingAsync(created.Id);

        // Assert
        var found = await bookings.GetBookingByIdAsync(created.Id);
        found.Status.Should().Be(BookingStatus.Confirmed);
        found.ProcessedAt.Should().Be(createdAt.AddMinutes(5));
    }

    [Fact]
    public async Task CreateBooking_MultipleBookings_HaveUniqueIds()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent();

        // Act
        var first = await bookings.CreateBookingAsync(eventId);
        var second = await bookings.CreateBookingAsync(eventId);

        // Assert
        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public async Task GetBookingById_ReturnsCreatedBooking()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent();
        var created = await bookings.CreateBookingAsync(eventId);

        // Act
        var found = await bookings.GetBookingByIdAsync(created.Id);

        // Assert
        found.Should().BeEquivalentTo(created);
    }

    [Fact]
    public async Task GetBookingById_AfterConfirm_ReflectsStatusChange()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent();
        var created = await bookings.CreateBookingAsync(eventId);

        // Act
        await bookings.ConfirmBookingAsync(created.Id);
        var found = await bookings.GetBookingByIdAsync(created.Id);

        // Assert
        found.Status.Should().Be(BookingStatus.Confirmed);
        found.ProcessedAt.Should().NotBeNull();
        found.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetBookingById_AfterReject_ReflectsStatusChange()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent();
        var created = await bookings.CreateBookingAsync(eventId);

        // Act
        await bookings.RejectBookingAsync(created.Id);
        var found = await bookings.GetBookingByIdAsync(created.Id);

        // Assert
        found.Status.Should().Be(BookingStatus.Rejected);
        found.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetPendingBookings_ReturnsOnlyPendingBookings()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent();
        var toConfirm = await bookings.CreateBookingAsync(eventId);
        var toReject = await bookings.CreateBookingAsync(eventId);
        var staysPending = await bookings.CreateBookingAsync(eventId);

        // Act
        await bookings.ConfirmBookingAsync(toConfirm.Id);
        await bookings.RejectBookingAsync(toReject.Id);
        var pending = await bookings.GetPendingBookingsAsync();

        // Assert
        pending.Select(b => b.Id).Should().Equal(staysPending.Id);
    }

    [Fact]
    public async Task ConfirmBooking_AlreadyRejectedBooking_IsIgnored()
    {
        // Arrange
        var time = new FixedTimeProvider(new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent(timeProvider: time);
        var created = await bookings.CreateBookingAsync(eventId);

        // Act
        await bookings.RejectBookingAsync(created.Id);
        time.Advance(TimeSpan.FromMinutes(5));
        await bookings.ConfirmBookingAsync(created.Id);

        // Assert
        var found = await bookings.GetBookingByIdAsync(created.Id);
        found.Status.Should().Be(BookingStatus.Rejected);
        found.ProcessedAt.Should().Be(created.CreatedAt, "повторная обработка не меняет уже обработанную бронь");
    }

    [Fact]
    public async Task RejectBooking_AlreadyConfirmedBooking_IsIgnored()
    {
        // Arrange
        var time = new FixedTimeProvider(new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent(timeProvider: time);
        var created = await bookings.CreateBookingAsync(eventId);

        // Act
        await bookings.ConfirmBookingAsync(created.Id);
        time.Advance(TimeSpan.FromMinutes(5));
        await bookings.RejectBookingAsync(created.Id);

        // Assert
        var found = await bookings.GetBookingByIdAsync(created.Id);
        found.Status.Should().Be(BookingStatus.Confirmed);
        found.ProcessedAt.Should().Be(created.CreatedAt);
    }

    [Fact]
    public async Task CreateBooking_UnknownEvent_ThrowsNotFoundException()
    {
        // Arrange
        var (bookings, _, _) = BookingTestData.CreateWithEvent();

        // Act
        var act = () => bookings.CreateBookingAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдено*");
    }

    [Fact]
    public async Task CreateBooking_AfterEventDeleted_ThrowsNotFoundException()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent();

        // Act
        events.Delete(eventId);
        var act = () => bookings.CreateBookingAsync(eventId);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдено*");
    }

    [Fact]
    public async Task GetBookingById_UnknownId_ThrowsNotFoundException()
    {
        // Arrange
        var (bookings, _, _) = BookingTestData.CreateWithEvent();

        // Act
        var act = () => bookings.GetBookingByIdAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдена*");
    }

    [Fact]
    public async Task CreateBooking_DecreasesAvailableSeats()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent(totalSeats: 5);

        // Act
        await bookings.CreateBookingAsync(eventId);

        // Assert
        events.GetById(eventId).AvailableSeats.Should().Be(4);
    }

    [Fact]
    public async Task CreateBooking_MultipleBookingsUpToLimit_AllSucceedWithUniqueIds()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent(totalSeats: 3);

        // Act
        var first = await bookings.CreateBookingAsync(eventId);
        var second = await bookings.CreateBookingAsync(eventId);
        var third = await bookings.CreateBookingAsync(eventId);

        // Assert
        new[] { first.Id, second.Id, third.Id }.Should().OnlyHaveUniqueItems();
        events.GetById(eventId).AvailableSeats.Should().Be(0);
    }

    [Fact]
    public async Task CreateBooking_SeatsExhausted_ThrowsNoAvailableSeatsException()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent(totalSeats: 1);
        await bookings.CreateBookingAsync(eventId);

        // Act
        var act = () => bookings.CreateBookingAsync(eventId);

        // Assert
        await act.Should().ThrowAsync<NoAvailableSeatsException>()
            .WithMessage(NoAvailableSeatsException.DefaultMessage);
    }

    [Fact]
    public async Task RejectBooking_ReleasesSeatAndAllowsNewBooking()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent(totalSeats: 1);
        var created = await bookings.CreateBookingAsync(eventId);

        // Act
        await bookings.RejectBookingAsync(created.Id);
        var replacement = await bookings.CreateBookingAsync(eventId);

        // Assert
        events.GetById(eventId).AvailableSeats.Should().Be(0);
        (await bookings.GetBookingByIdAsync(created.Id)).Status.Should().Be(BookingStatus.Rejected);
        replacement.Id.Should().NotBe(created.Id);
    }

    [Fact]
    public async Task RejectBooking_AfterEventDeleted_RejectsWithoutSeatRelease()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent(totalSeats: 1);
        var created = await bookings.CreateBookingAsync(eventId);
        events.Delete(eventId);

        // Act
        await bookings.RejectBookingAsync(created.Id);

        // Assert
        (await bookings.GetBookingByIdAsync(created.Id)).Status.Should().Be(BookingStatus.Rejected);
    }
}
