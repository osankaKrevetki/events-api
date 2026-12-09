using EventsApi.Exceptions;
using EventsApi.Models;
using EventsApi.Services;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты конкурентного создания броней: реальный параллелизм через Task.Run + Task.WhenAll.
/// </summary>
public class BookingServiceConcurrencyTests
{
    [Fact]
    public async Task CreateBooking_20ConcurrentRequests_5Seats_Exactly5Succeed()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent(totalSeats: 5);

        // Act
        var results = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => TryBookAsync(bookings, eventId)));

        var succeeded = results.Where(b => b is not null).Cast<Booking>().ToList();

        // Assert
        succeeded.Should().HaveCount(5);
        results.Count(b => b is null).Should().Be(15);
        succeeded.Select(b => b.Id).Should().OnlyHaveUniqueItems();
        events.GetById(eventId).AvailableSeats.Should().Be(0);
    }

    [Fact]
    public async Task CreateBooking_10ConcurrentRequests_10Seats_AllSucceedWithUniqueIds()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent(totalSeats: 10);

        // Act
        var results = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(_ => TryBookAsync(bookings, eventId)));

        var succeeded = results.Where(b => b is not null).Cast<Booking>().ToList();

        // Assert
        succeeded.Should().HaveCount(10);
        succeeded.Select(b => b.Id).Should().OnlyHaveUniqueItems();
    }

    private static async Task<Booking?> TryBookAsync(BookingService bookings, Guid eventId)
    {
        try
        {
            return await Task.Run(() => bookings.CreateBookingAsync(eventId));
        }
        catch (NoAvailableSeatsException)
        {
            return null;
        }
    }
}
