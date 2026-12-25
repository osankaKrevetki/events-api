using EventsApi.Models;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты мест события: резервирование и освобождение держат инвариант
/// AvailableSeats ≤ TotalSeats и работают на самой сущности.
/// </summary>
public class EventTests
{
    [Fact]
    public void TryReserveSeats_EnoughSeats_DecreasesAvailableSeats()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 5);

        // Act
        var reserved = @event.TryReserveSeats();

        // Assert
        reserved.Should().BeTrue();
        @event.AvailableSeats.Should().Be(4);
        @event.TotalSeats.Should().Be(5);
    }

    [Fact]
    public void TryReserveSeats_MultipleSeats_ReservesRequestedCount()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 5);

        // Act
        var reserved = @event.TryReserveSeats(3);

        // Assert
        reserved.Should().BeTrue();
        @event.AvailableSeats.Should().Be(2);
    }

    [Fact]
    public void TryReserveSeats_NotEnoughSeats_ReturnsFalse()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 1);
        @event.TryReserveSeats();

        // Act
        var reserved = @event.TryReserveSeats();

        // Assert
        reserved.Should().BeFalse();
    }

    [Fact]
    public void ReleaseSeats_RestoresAvailableSeats()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 5);
        @event.TryReserveSeats();

        // Act
        @event.ReleaseSeats();

        // Assert
        @event.AvailableSeats.Should().Be(5);
        @event.TotalSeats.Should().Be(5);
    }

    [Fact]
    public void ReleaseSeats_DoesNotExceedTotalSeats()
    {
        // Arrange
        var @event = TestEventData.MakeEvent(totalSeats: 5);

        // Act
        @event.ReleaseSeats(10);

        // Assert
        @event.AvailableSeats.Should().Be(5);
    }
}
