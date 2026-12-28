using EventsApi.Application.Dtos;
using EventsApi.Application.Services;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Пагинация мероприятий в GetEvents.
/// </summary>
public class EventServicePaginationTests : IDisposable
{
    private static readonly DateTime Start = new(2026, 1, 1, 10, 0, 0);

    private readonly TestScope _test = new();

    private IEventService Service => _test.Events;

    public void Dispose() => _test.Dispose();

    [Fact]
    public async Task DefaultPagination_ReturnsFirstTenEventsOrderedByStart()
    {
        // Arrange
        await SeedEventsAsync(25);

        // Act
        var result = await Service.GetEventsAsync(new EventQuery());

        // Assert
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.Items.Should().HaveCount(10);
        result.TotalCount.Should().Be(25);
        result.TotalPages.Should().Be(3);
        result.Items.First().Title.Should().Be("Мероприятие 01");
    }

    [Fact]
    public async Task SecondPage_ReturnsNextTenEvents()
    {
        // Arrange
        await SeedEventsAsync(25);

        // Act
        var result = await Service.GetEventsAsync(TestEventData.Page(page: 2));

        // Assert
        result.Page.Should().Be(2);
        result.Items.Should().HaveCount(10);
        result.Items.First().Title.Should().Be("Мероприятие 11");
    }

    [Fact]
    public async Task LastPage_ReturnsRemainingEvents()
    {
        // Arrange
        await SeedEventsAsync(25);

        // Act
        var result = await Service.GetEventsAsync(TestEventData.Page(page: 3));

        // Assert
        result.Items.Should().HaveCount(5);
        result.Items.First().Title.Should().Be("Мероприятие 21");
        result.Items.Last().Title.Should().Be("Мероприятие 25");
    }

    [Fact]
    public async Task PageBeyondLast_ReturnsEmptyItemsButKeepsTotalCount()
    {
        // Arrange
        await SeedEventsAsync(25);

        // Act
        var result = await Service.GetEventsAsync(TestEventData.Page(page: 99));

        // Assert
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(25);
    }

    [Fact]
    public async Task PageSize_LimitsItemsOnPage()
    {
        // Arrange
        await SeedEventsAsync(25);

        // Act
        var result = await Service.GetEventsAsync(TestEventData.Page(pageSize: 7));

        // Assert
        result.Items.Should().HaveCount(7);
        result.TotalPages.Should().Be(4);
    }

    [Fact]
    public async Task Items_AreOrderedByStartDateAscending()
    {
        // Arrange
        await SeedEventsAsync(25);

        // Act
        var result = await Service.GetEventsAsync(TestEventData.Page(pageSize: 25));

        // Assert
        result.Items.Should().BeInAscendingOrder(e => e.StartAt);
    }

    private async Task SeedEventsAsync(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await Service.CreateAsync(TestEventData.MakeEvent(
                $"Мероприятие {i + 1:00}", Start.AddDays(i), Start.AddDays(i).AddHours(2)));
        }
    }
}
