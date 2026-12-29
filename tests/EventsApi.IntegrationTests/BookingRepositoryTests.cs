using EventsApi.Infrastructure.Persistence;
using EventsApi.Infrastructure.Persistence.Repositories;
using EventsApi.Domain;
using FluentAssertions;
using Xunit;

namespace EventsApi.IntegrationTests;

/// <summary>
/// Интеграционные тесты репозитория броней на реальном PostgreSQL.
/// </summary>
[Collection("postgres")]
public sealed class BookingRepositoryTests
{
    private readonly DatabaseFixture _fixture;

    public BookingRepositoryTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ThenFindAsync_ReturnsSavedBookingWithPendingStatus()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var eventRepository = new EventRepository(context);
        var bookingRepository = new BookingRepository(context);

        var @event = TestData.DotNetConf();
        await eventRepository.AddAsync(@event);
        var booking = Booking.CreatePending(@event.Id, new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));

        // Act
        await bookingRepository.AddAsync(booking);
        await context.SaveChangesAsync();

        // Assert — чтение свежим контекстом, чтобы увидеть именно базу
        await using var verification = _fixture.CreateContext();
        var found = await new BookingRepository(verification).FindAsync(booking.Id);

        found.Should().NotBeNull();
        found!.EventId.Should().Be(@event.Id);
        found.Status.Should().Be(BookingStatus.Pending);
        found.CreatedAt.Should().Be(booking.CreatedAt);
        found.ProcessedAt.Should().BeNull();
    }

    [Fact]
    public async Task FindAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new BookingRepository(context);

        // Act
        var found = await repository.FindAsync(Guid.NewGuid());

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task FindTrackedAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new BookingRepository(context);

        // Act
        var found = await repository.FindTrackedAsync(Guid.NewGuid());

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task FindPendingAsync_ReturnsOnlyPendingBookings()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var eventRepository = new EventRepository(context);
        var bookingRepository = new BookingRepository(context);

        var @event = TestData.MakeEvent(totalSeats: 10);
        await eventRepository.AddAsync(@event);

        var toConfirm = Booking.CreatePending(@event.Id, DateTime.UtcNow);
        var toReject = Booking.CreatePending(@event.Id, DateTime.UtcNow);
        var staysPending = Booking.CreatePending(@event.Id, DateTime.UtcNow);
        await bookingRepository.AddAsync(toConfirm);
        await bookingRepository.AddAsync(toReject);
        await bookingRepository.AddAsync(staysPending);
        await context.SaveChangesAsync();

        // Act
        var trackedToConfirm = (await bookingRepository.FindTrackedAsync(toConfirm.Id))!;
        trackedToConfirm.Confirm(DateTime.UtcNow);

        var trackedToReject = (await bookingRepository.FindTrackedAsync(toReject.Id))!;
        trackedToReject.Reject(DateTime.UtcNow);
        await context.SaveChangesAsync();

        await using var verificationContext = _fixture.CreateContext();
        var pending = await new BookingRepository(verificationContext).FindPendingAsync();

        // Assert
        pending.Select(b => b.Id).Should().Equal(staysPending.Id);
    }

    [Fact]
    public async Task FindTrackedAsync_StatusTransitionSavedViaUnitOfWork()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var eventRepository = new EventRepository(context);
        var bookingRepository = new BookingRepository(context);

        var @event = TestData.DotNetConf();
        await eventRepository.AddAsync(@event);

        var booking = Booking.CreatePending(@event.Id, DateTime.UtcNow);
        await bookingRepository.AddAsync(booking);
        await context.SaveChangesAsync();

        var processedAt = DateTime.UtcNow;

        // Act
        var tracked = (await bookingRepository.FindTrackedAsync(booking.Id))!;
        tracked.Confirm(processedAt);
        await context.SaveChangesAsync();

        // Assert
        await using var verification = _fixture.CreateContext();
        var found = await new BookingRepository(verification).FindAsync(booking.Id);

        found!.Status.Should().Be(BookingStatus.Confirmed);
        found.ProcessedAt.Should().NotBeNull();
        // timestamptz хранит микросекунды — сверяем с допуском в 1 миллисекунду
        found.CreatedAt.Should().BeCloseTo(booking.CreatedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task RemovedEvent_CascadesItsBookings()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var eventRepository = new EventRepository(context);
        var bookingRepository = new BookingRepository(context);

        var @event = TestData.DotNetConf();
        await eventRepository.AddAsync(@event);

        var booking = Booking.CreatePending(@event.Id, DateTime.UtcNow);
        await bookingRepository.AddAsync(booking);
        await context.SaveChangesAsync();

        // Act
        var trackedEvent = (await eventRepository.FindTrackedAsync(@event.Id))!;
        eventRepository.Remove(trackedEvent);
        await context.SaveChangesAsync();

        // Assert — FK ON DELETE CASCADE: бронь ушла вместе с мероприятием
        await using var verification = _fixture.CreateContext();
        var foundBooking = await new BookingRepository(verification).FindAsync(booking.Id);
        foundBooking.Should().BeNull();
    }
}
