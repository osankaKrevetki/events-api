using EventsApi.Models;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты мест события: резервирование и освобождение не меняют личность события
/// и не ломают инвариант AvailableSeats ≤ TotalSeats.
/// </summary>
public class EventTests
{
    [Fact]
    public void TryReserveSeats_EnoughSeats_ReturnsEventWithDecreasedAvailableSeats()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 5);

        // Act
        var reserved = @event.TryReserveSeats();

        // Assert
        reserved.Should().NotBeNull();
        reserved!.AvailableSeats.Should().Be(4);
        reserved.TotalSeats.Should().Be(5);
        reserved.Id.Should().Be(@event.Id);
    }

    [Fact]
    public void TryReserveSeats_MultipleSeats_ReservesRequestedCount()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 5);

        // Act
        var reserved = @event.TryReserveSeats(3);

        // Assert
        reserved!.AvailableSeats.Should().Be(2);
    }

    [Fact]
    public void TryReserveSeats_NotEnoughSeats_ReturnsNull()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 1).TryReserveSeats()!;

        // Act
        var reserved = @event.TryReserveSeats();

        // Assert
        reserved.Should().BeNull();
    }

    [Fact]
    public void ReleaseSeats_RestoresAvailableSeats()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 5).TryReserveSeats()!;

        // Act
        var released = @event.ReleaseSeats();

        // Assert
        released.AvailableSeats.Should().Be(5);
        released.TotalSeats.Should().Be(5);
    }

    [Fact]
    public void ReleaseSeats_DoesNotExceedTotalSeats()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 5);

        // Act
        var released = @event.ReleaseSeats(10);

        // Assert
        released.AvailableSeats.Should().Be(5);
    }
}
