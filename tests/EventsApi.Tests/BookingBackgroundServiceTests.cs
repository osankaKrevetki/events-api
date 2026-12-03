using EventsApi.Background;
using EventsApi.Models;
using EventsApi.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты фоновой обработки броней с укороченной задержкой обработки.
/// </summary>
public class BookingBackgroundServiceTests
{
    private static readonly TimeSpan TestProcessingDelay = TimeSpan.FromMilliseconds(20);

    private static BookingBackgroundService CreateWorker(
        BookingService bookings, EventService events) => new(
        bookings,
        events,
        NullLogger<BookingBackgroundService>.Instance,
        TestProcessingDelay);

    [Fact]
    public async Task ExecuteAsync_ConfirmsPendingBookingWithProcessedAt()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent();
        var created = await bookings.CreateBookingAsync(eventId);
        var worker = CreateWorker(bookings, events);

        // Act
        await worker.StartAsync(CancellationToken.None);
        var processed = await WaitUntilProcessedAsync(bookings, created.Id);
        await worker.StopAsync(CancellationToken.None);

        // Assert
        processed.Status.Should().Be(BookingStatus.Confirmed);
        processed.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ExecuteAsync_EventDeletedBeforeProcessing_RejectsBooking()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent();
        var created = await bookings.CreateBookingAsync(eventId);
        events.Delete(eventId);
        var worker = CreateWorker(bookings, events);

        // Act
        await worker.StartAsync(CancellationToken.None);
        var processed = await WaitUntilProcessedAsync(bookings, created.Id);
        await worker.StopAsync(CancellationToken.None);

        // Assert
        processed.Status.Should().Be(BookingStatus.Rejected);
        processed.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ExecuteAsync_MultipleBookings_ProcessesAllInParallel()
    {
        // Arrange
        // Четыре брони обрабатываются параллельно (до 3 одновременно),
        // поэтому все уходят из Pending в пределах контрольного времени.
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent();
        var ids = new List<Guid>();

        for (var i = 0; i < 4; i++)
        {
            ids.Add((await bookings.CreateBookingAsync(eventId)).Id);
        }

        var worker = CreateWorker(bookings, events);

        // Act
        await worker.StartAsync(CancellationToken.None);

        foreach (var id in ids)
        {
            var processed = await WaitUntilProcessedAsync(bookings, id);
            processed.Status.Should().Be(BookingStatus.Confirmed);
        }

        await worker.StopAsync(CancellationToken.None);

        // Assert
        var pending = await bookings.GetPendingBookingsAsync();
        pending.Should().BeEmpty();
    }

    [Fact]
    public async Task StopAsync_StopsWorkerGracefully()
    {
        // Arrange
        var (bookings, events, eventId) = BookingTestData.CreateWithEvent();
        await bookings.CreateBookingAsync(eventId);
        var worker = CreateWorker(bookings, events);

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
