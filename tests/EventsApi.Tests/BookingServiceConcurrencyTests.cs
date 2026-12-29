using EventsApi.Domain.Exceptions;
using EventsApi.Domain;
using EventsApi.Application.Services;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты конкурентного создания броней: реальный параллелизм через Task.Run + Task.WhenAll,
/// каждый запрос — в собственном scope со своим DbContext.
/// </summary>
public class BookingServiceConcurrencyTests
{
    private static async Task<Booking?> TryBookAsync(TestScope test, Guid eventId)
    {
        // Свой scope на каждый конкурентный запрос — свой DbContext.
        using var scope = test.Provider.CreateScope();
        var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

        try
        {
            return await Task.Run(() => bookings.CreateBookingAsync(eventId));
        }
        catch (NoAvailableSeatsException)
        {
            return null;
        }
    }

    [Fact]
    public async Task CreateBooking_20ConcurrentRequests_5Seats_Exactly5Succeed()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = (await test.Events.CreateAsync(
            TestEventData.MakeEvent(totalSeats: 5))).Id;

        // Act
        var results = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => TryBookAsync(test, eventId)));

        var succeeded = results.Where(b => b is not null).Cast<Booking>().ToList();

        // Assert
        succeeded.Should().HaveCount(5);
        results.Count(b => b is null).Should().Be(15);
        succeeded.Select(b => b.Id).Should().OnlyHaveUniqueItems();
        (await test.Events.GetByIdAsync(eventId)).AvailableSeats.Should().Be(0);
    }

    [Fact]
    public async Task CreateBooking_10ConcurrentRequests_10Seats_AllSucceedWithUniqueIds()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = (await test.Events.CreateAsync(
            TestEventData.MakeEvent(totalSeats: 10))).Id;

        // Act
        var results = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(_ => TryBookAsync(test, eventId)));

        var succeeded = results.Where(b => b is not null).Cast<Booking>().ToList();

        // Assert
        succeeded.Should().HaveCount(10);
        succeeded.Select(b => b.Id).Should().OnlyHaveUniqueItems();
    }
}
