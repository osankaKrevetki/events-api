using EventsApi.Application.Background;
using EventsApi.Domain;
using EventsApi.Domain.Exceptions;
using EventsApi.Application.Services;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Тесты фоновой обработки броней с укороченной задержкой обработки.
/// </summary>
public class BookingBackgroundServiceTests
{
    private static readonly TimeSpan TestProcessingDelay = TimeSpan.FromMilliseconds(20);

    private static readonly TimeSpan SlowProcessingDelay = TimeSpan.FromMilliseconds(300);

    private static BookingBackgroundService CreateWorker(TestScope test) => new(
        test.Provider.GetRequiredService<IServiceScopeFactory>(),
        NullLogger<BookingBackgroundService>.Instance,
        TestProcessingDelay);

    [Fact]
    public async Task ExecuteAsync_ConfirmsPendingBookingWithProcessedAt()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = (await test.Events.CreateAsync(TestEventData.MakeEvent())).Id;
        var created = await test.Bookings.CreateBookingAsync(eventId);
        var worker = CreateWorker(test);

        // Act
        await worker.StartAsync(CancellationToken.None);
        var processed = await WaitUntilProcessedAsync(test, created.Id);
        await worker.StopAsync(CancellationToken.None);

        // Assert
        processed.Status.Should().Be(BookingStatus.Confirmed);
        processed.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ExecuteAsync_BookingVanishedDuringProcessing_WorkerContinues()
    {
        // Arrange
        // Бронь подобрана в работу, но исчезла до обработки (событие удалено вместе
        // с бронью по каскаду): воркер фиксирует это отдельной веткой, не пытается
        // отклонить пропавшую бронь и обрабатывает остальные.
        using var test = new TestScope();
        var doomedEventId = (await test.Events.CreateAsync(TestEventData.MakeEvent())).Id;
        var doomed = await test.Bookings.CreateBookingAsync(doomedEventId);

        var healthyEventId = (await test.Events.CreateAsync(
            TestEventData.MakeEvent("Здоровое мероприятие"))).Id;
        var healthy = await test.Bookings.CreateBookingAsync(healthyEventId);

        var worker = new BookingBackgroundService(
            test.Provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<BookingBackgroundService>.Instance,
            SlowProcessingDelay);

        // Act
        await worker.StartAsync(CancellationToken.None);
        await Task.Delay(100); // воркер успевает подобрать обе брони в работу
        await test.Events.DeleteAsync(doomedEventId);

        var processed = await WaitUntilProcessedAsync(test, healthy.Id);
        await worker.StopAsync(CancellationToken.None);

        // Assert
        processed.Status.Should().Be(BookingStatus.Confirmed);
        var act = () => test.Bookings.GetBookingByIdAsync(doomed.Id);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ExecuteAsync_MultipleBookings_ProcessesAllInParallel()
    {
        // Arrange
        // Четыре брони обрабатываются параллельно (каждая в своём scope),
        // поэтому все уходят из Pending в пределах контрольного времени.
        using var test = new TestScope();
        var eventId = (await test.Events.CreateAsync(
            TestEventData.MakeEvent(totalSeats: 10))).Id;

        var ids = new List<Guid>();

        for (var i = 0; i < 4; i++)
        {
            ids.Add((await test.Bookings.CreateBookingAsync(eventId)).Id);
        }

        var worker = CreateWorker(test);

        // Act
        await worker.StartAsync(CancellationToken.None);

        foreach (var id in ids)
        {
            var processed = await WaitUntilProcessedAsync(test, id);
            processed.Status.Should().Be(BookingStatus.Confirmed);
        }

        await worker.StopAsync(CancellationToken.None);

        // Assert
        var pending = await test.Bookings.GetPendingBookingsAsync();
        pending.Should().BeEmpty();
    }

    [Fact]
    public async Task StopAsync_StopsWorkerGracefully()
    {
        // Arrange
        using var test = new TestScope();
        var eventId = (await test.Events.CreateAsync(TestEventData.MakeEvent())).Id;
        await test.Bookings.CreateBookingAsync(eventId);
        var worker = CreateWorker(test);

        // Act
        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        // Assert
        worker.ExecuteTask.Should().NotBeNull();
        worker.ExecuteTask!.Status.Should().Be(TaskStatus.RanToCompletion);
    }

    /// <summary>Ждёт ухода брони из статуса Pending, опрашивая сервис, не дольше 5 секунд.</summary>
    private static async Task<Booking> WaitUntilProcessedAsync(TestScope test, Guid bookingId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (DateTime.UtcNow < deadline)
        {
            var booking = await test.Bookings.GetBookingByIdAsync(bookingId);
            if (booking.Status != BookingStatus.Pending)
            {
                return booking;
            }

            await Task.Delay(20);
        }

        throw new TimeoutException($"Бронь '{bookingId}' не была обработана за 5 секунд.");
    }
}
