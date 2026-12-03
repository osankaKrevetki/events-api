using EventsApi.Models;
using EventsApi.Background;
using EventsApi.Services;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты фоновой обработки броней с укороченной задержкой обработки.
/// </summary>
public class BookingBackgroundServiceTests
{
    private static readonly TimeSpan TestProcessingDelay = TimeSpan.FromMilliseconds(20);

    [Fact]
    public async Task ExecuteAsync_ConfirmsPendingBookingWithProcessedAt()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent();
        var created = await bookings.CreateBookingAsync(eventId);
        var worker = new BookingBackgroundService(
            bookings, NullLogger<BookingBackgroundService>.Instance, TestProcessingDelay);

        // Act
        await worker.StartAsync(CancellationToken.None);
        var processed = await WaitUntilProcessedAsync(bookings, created.Id);
        await worker.StopAsync(CancellationToken.None);

        // Assert
        processed.Status.Should().Be(BookingStatus.Confirmed);
        processed.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task StopAsync_StopsWorkerGracefully()
    {
        // Arrange
        var (bookings, _, eventId) = BookingTestData.CreateWithEvent();
        await bookings.CreateBookingAsync(eventId);
        var worker = new BookingBackgroundService(
            bookings, NullLogger<BookingBackgroundService>.Instance, TestProcessingDelay);

        // Act
        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        // Assert
        worker.ExecuteTask.Should().NotBeNull();
        worker.ExecuteTask!.Status.Should().Be(TaskStatus.RanToCompletion);
    }

    /// <summary>Ждёт ухода брони из статуса Pending, опрашивая сервис, не дольше 5 секунд.</summary>
    private static async Task<Booking> WaitUntilProcessedAsync(IBookingService bookings, Guid bookingId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (DateTime.UtcNow < deadline)
        {
            var booking = await bookings.GetBookingByIdAsync(bookingId);
            if (booking.Status != BookingStatus.Pending)
            {
                return booking;
            }

            await Task.Delay(20);
        }

        throw new TimeoutException($"Бронь '{bookingId}' не была обработана за 5 секунд.");
    }
}
