using EventsApi.Application.Dtos;
using EventsApi.Domain.Exceptions;
using EventsApi.Application.Services;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Неуспешные сценарии: отсутствующие мероприятия, некорректные данные и параметры пагинации.
/// </summary>
public class EventServiceValidationTests : IDisposable
{
    private readonly TestScope _test = new();

    private IEventService Service => _test.Events;

    public void Dispose() => _test.Dispose();

    [Fact]
    public async Task GetById_UnknownId_ThrowsNotFoundException()
    {
        // Arrange / Act
        var act = () => Service.GetByIdAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдено*");
    }

    [Fact]
    public async Task Update_UnknownId_ThrowsNotFoundException()
    {
        // Arrange / Act
        var act = () => Service.UpdateAsync(Guid.NewGuid(), TestEventData.MakeEvent());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдено*");
    }

    [Fact]
    public async Task Delete_UnknownId_ThrowsNotFoundException()
    {
        // Arrange / Act
        var act = () => Service.DeleteAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*не найдено*");
    }

    [Fact]
    public async Task Create_EndAtBeforeStartAt_ThrowsValidationException()
    {
        // Arrange
        var newEvent = TestEventData.MakeEvent(
            start: TestEventData.Feb1,
            end: TestEventData.Jan10);

        // Act
        var act = () => Service.CreateAsync(newEvent);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*дата окончания*");
    }

    [Fact]
    public async Task Create_EndAtEqualToStartAt_ThrowsValidationException()
    {
        // Arrange
        var newEvent = TestEventData.MakeEvent(
            start: TestEventData.Feb1,
            end: TestEventData.Feb1);

        // Act
        var act = () => Service.CreateAsync(newEvent);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*дата окончания*");
    }

    [Fact]
    public async Task Update_EndAtBeforeStartAt_ThrowsValidationException()
    {
        // Arrange
        var created = await Service.CreateAsync(TestEventData.DotNetConf());
        var updated = TestEventData.MakeEvent(
            start: TestEventData.Mar5,
            end: TestEventData.Feb1);

        // Act
        var act = () => Service.UpdateAsync(created.Id, updated);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*дата окончания*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_EmptyOrWhitespaceTitle_ThrowsValidationException(string title)
    {
        // Arrange
        var newEvent = TestEventData.MakeEvent(title);

        // Act
        var act = () => Service.CreateAsync(newEvent);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*название*");
    }

    [Fact]
    public async Task Create_TitleLongerThanMax_ThrowsValidationException()
    {
        // Arrange
        var newEvent = TestEventData.MakeEvent(new string('а', 201));

        // Act
        var act = () => Service.CreateAsync(newEvent);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*200*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Create_TotalSeatsNotPositive_ThrowsValidationException(int totalSeats)
    {
        // Arrange
        var newEvent = TestEventData.MakeEvent(totalSeats: totalSeats);

        // Act
        var act = () => Service.CreateAsync(newEvent);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*TotalSeats*");
    }

    [Fact]
    public async Task Update_ChangedTotalSeats_PreservesBookedSeats()
    {
        // Arrange
        var created = await Service.CreateAsync(TestEventData.MakeEvent(totalSeats: 5));
        await Service.TryReserveSeatsAsync(created.Id);

        // Act — расширяем зал до 10 мест при одном занятом
        var updated = await Service.UpdateAsync(created.Id, TestEventData.MakeEvent(totalSeats: 10));

        // Assert
        updated.TotalSeats.Should().Be(10);
        updated.AvailableSeats.Should().Be(9);
    }

    [Fact]
    public async Task GetEvents_PageLessThanOne_ThrowsValidationException()
    {
        // Arrange
        var query = TestEventData.Page(page: 0);

        // Act
        var act = () => Service.GetEventsAsync(query);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*page*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task GetEvents_PageSizeOutOfRange_ThrowsValidationException(int pageSize)
    {
        // Arrange
        var query = TestEventData.Page(pageSize: pageSize);

        // Act
        var act = () => Service.GetEventsAsync(query);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*pageSize*");
    }

    [Fact]
    public async Task GetEvents_NullQuery_ThrowsArgumentNullException()
    {
        // Arrange / Act
        var act = () => Service.GetEventsAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
