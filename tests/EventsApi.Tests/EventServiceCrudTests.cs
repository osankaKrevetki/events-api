using EventsApi.Application.Dtos;
using EventsApi.Domain.Exceptions;
using EventsApi.Application.Services;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Успешные сценарии CRUD-операций EventService.
/// </summary>
public class EventServiceCrudTests : IDisposable
{
    private readonly TestScope _test = new();

    private IEventService Service => _test.Events;

    public void Dispose() => _test.Dispose();

    [Fact]
    public async Task Create_AssignsIdAndStoresEvent()
    {
        // Arrange
        var newEvent = TestEventData.MakeEvent();

        // Act
        var created = await Service.CreateAsync(newEvent);
        var stored = await Service.GetByIdAsync(created.Id);

        // Assert
        created.Id.Should().NotBeEmpty();
        stored.Should().BeEquivalentTo(created);
    }

    [Fact]
    public async Task Create_ReturnsEventWithGivenFields()
    {
        // Arrange
        var newEvent = TestEventData.DotNetConf();

        // Act
        var created = await Service.CreateAsync(newEvent);

        // Assert
        created.Title.Should().Be("DotNet Conf");
        created.Description.Should().Be("Конференция по .NET");
        created.StartAt.Should().Be(TestEventData.Jan10);
        created.EndAt.Should().Be(TestEventData.Jan12);
    }

    [Fact]
    public async Task Create_TwoEvents_GetDifferentIds()
    {
        // Arrange / Act
        var first = await Service.CreateAsync(TestEventData.DotNetConf());
        var second = await Service.CreateAsync(TestEventData.PythonMeetup());

        // Assert
        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public async Task GetEvents_WithoutFilters_ReturnsAllCreatedEvents()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(new EventQuery());

        // Assert
        result.TotalCount.Should().Be(3);
        result.Items.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetById_ReturnsCreatedEvent()
    {
        // Arrange
        var created = await Service.CreateAsync(TestEventData.PythonMeetup());

        // Act
        var found = await Service.GetByIdAsync(created.Id);

        // Assert
        found.Should().BeEquivalentTo(created);
    }

    [Fact]
    public async Task Update_ReplacesAllEditableFields()
    {
        // Arrange
        var created = await Service.CreateAsync(TestEventData.DotNetConf());
        var updated = TestEventData.MakeEvent(
            "DotNet Conf 2027",
            TestEventData.Feb1,
            TestEventData.Feb3,
            "Обновлённое описание");

        // Act
        var result = await Service.UpdateAsync(created.Id, updated);
        var stored = await Service.GetByIdAsync(created.Id);

        // Assert
        result.Id.Should().Be(created.Id);
        result.Title.Should().Be("DotNet Conf 2027");
        result.Description.Should().Be("Обновлённое описание");
        result.StartAt.Should().Be(TestEventData.Feb1);
        result.EndAt.Should().Be(TestEventData.Feb3);
        stored.Should().BeEquivalentTo(result);
    }

    [Fact]
    public async Task Delete_RemovesEvent()
    {
        // Arrange
        await SeedThreeEventsAsync();
        var created = await Service.CreateAsync(TestEventData.MakeEvent("Лишнее мероприятие"));

        // Act
        await Service.DeleteAsync(created.Id);
        var result = await Service.GetEventsAsync(new EventQuery());
        var act = () => Service.GetByIdAsync(created.Id);

        // Assert
        result.TotalCount.Should().Be(3);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    private async Task SeedThreeEventsAsync()
    {
        await Service.CreateAsync(TestEventData.DotNetConf());
        await Service.CreateAsync(TestEventData.PythonMeetup());
        await Service.CreateAsync(TestEventData.DotNetParty());
    }
}
