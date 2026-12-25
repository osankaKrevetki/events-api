using EventsApi.Models;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты доменной модели Booking: смена статуса не меняет личность брони.
/// </summary>
public class BookingTests
{
    [Fact]
    public void CreatePending_SetsPendingStatusAndCreationTime()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        // Act
        var booking = Booking.CreatePending(eventId, createdAt);

        // Assert
        booking.Id.Should().NotBeEmpty();
        booking.EventId.Should().Be(eventId);
        booking.Status.Should().Be(BookingStatus.Pending);
        booking.CreatedAt.Should().Be(createdAt);
        booking.ProcessedAt.Should().BeNull();
    }

    [Fact]
    public void Confirm_SetsStatusAndProcessedAt_KeepsIdentity()
    {
        // Arrange
        var booking = Booking.CreatePending(Guid.NewGuid(), DateTime.UtcNow);
        var processedAt = DateTime.UtcNow.AddSeconds(5);

        // Act
        booking.Confirm(processedAt);

        // Assert
        booking.Status.Should().Be(BookingStatus.Confirmed);
        booking.ProcessedAt.Should().Be(processedAt);
        booking.EventId.Should().NotBeEmpty();
        booking.CreatedAt.Should().BeBefore(processedAt);
    }

    [Fact]
    public void Reject_SetsStatusAndProcessedAt_KeepsIdentity()
    {
        // Arrange
        var booking = Booking.CreatePending(Guid.NewGuid(), DateTime.UtcNow);
        var processedAt = DateTime.UtcNow.AddSeconds(5);

        // Act
        booking.Reject(processedAt);

        // Assert
        booking.Status.Should().Be(BookingStatus.Rejected);
        booking.ProcessedAt.Should().Be(processedAt);
        booking.EventId.Should().NotBeEmpty();
        booking.CreatedAt.Should().BeBefore(processedAt);
    }

    [Fact]
    public void Confirm_AlreadyProcessedBooking_ThrowsInvalidOperationException()
    {
        // Arrange
        var booking = Booking.CreatePending(Guid.NewGuid(), DateTime.UtcNow);
        booking.Confirm(DateTime.UtcNow);

        // Act
        var act = () => booking.Confirm(DateTime.UtcNow.AddSeconds(5));

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*уже обработана*");
    }

    [Fact]
    public void Reject_AlreadyProcessedBooking_ThrowsInvalidOperationException()
    {
        // Arrange
        var booking = Booking.CreatePending(Guid.NewGuid(), DateTime.UtcNow);
        booking.Reject(DateTime.UtcNow);

        // Act
        var act = () => booking.Reject(DateTime.UtcNow.AddSeconds(5));

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*уже обработана*");
    }
}
