using EventsApi.Application.Dtos;
using EventsApi.Application.Services;
using FluentAssertions;
using Xunit;

namespace EventsApi.Tests;

/// <summary>
/// Фильтрация мероприятий в GetEvents: по названию, датам и их комбинациям.
/// </summary>
public class EventServiceFilteringTests : IDisposable
{
    private readonly TestScope _test = new();

    private IEventService Service => _test.Events;

    public void Dispose() => _test.Dispose();

    [Fact]
    public async Task TitleFilter_IsCaseInsensitiveAndPartialMatch()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(new EventQuery { Title = "dotnet" });

        // Assert
        result.TotalCount.Should().Be(2);
        result.Items.Select(e => e.Title).Should().Contain("DotNet Conf").And.Contain("dotnet party");
    }

    [Fact]
    public async Task TitleFilter_WithoutMatch_ReturnsEmptyResult()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(new EventQuery { Title = "java" });

        // Assert
        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TitleFilter_EmptyOrWhitespace_IgnoredAndReturnsAll(string title)
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(new EventQuery { Title = title });

        // Assert
        result.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task FromFilter_ReturnsEventsStartingNotEarlier()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(new EventQuery { From = TestEventData.Feb1 });

        // Assert
        result.Items.Select(e => e.Title).Should().Contain("Python Meetup").And.Contain("dotnet party");
        result.Items.Should().NotContain(e => e.Title == "DotNet Conf");
    }

    [Fact]
    public async Task FromFilter_BoundaryDate_IncludesEventStartingExactlyAt()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(new EventQuery { From = TestEventData.Feb1 });

        // Assert
        result.Items.Should().Contain(e => e.Title == "Python Meetup" && e.StartAt == TestEventData.Feb1);
    }

    [Fact]
    public async Task ToFilter_ReturnsEventsEndingNotLater()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(new EventQuery { To = TestEventData.Feb3 });

        // Assert
        result.Items.Select(e => e.Title).Should().Contain("DotNet Conf").And.Contain("Python Meetup");
        result.Items.Should().NotContain(e => e.Title == "dotnet party");
    }

    [Fact]
    public async Task ToFilter_BoundaryDate_IncludesEventEndingExactlyAt()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(new EventQuery { To = TestEventData.Feb3 });

        // Assert
        result.Items.Should().Contain(e => e.Title == "Python Meetup" && e.EndAt == TestEventData.Feb3);
    }

    [Fact]
    public async Task FromAndToFilters_ReturnEventsWithinRange()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(
            new EventQuery { From = TestEventData.Jan12, To = TestEventData.Mar5 });

        // Assert
        result.Items.Single().Title.Should().Be("Python Meetup");
    }

    [Fact]
    public async Task CombinedFilters_WorkTogetherAsLogicalAnd()
    {
        // Arrange
        // title "dotnet" отсекает Python Meetup, From = 1 февраля отсекает DotNet Conf,
        // To = 6 марта по граничной дате включает dotnet party.
        await SeedThreeEventsAsync();
        var query = new EventQuery
        {
            Title = "dotnet",
            From = TestEventData.Feb1,
            To = TestEventData.Mar6
        };

        // Act
        var result = await Service.GetEventsAsync(query);

        // Assert
        result.Items.Single().Title.Should().Be("dotnet party");
    }

    [Fact]
    public async Task FromLaterThanTo_ReturnsEmptyResult()
    {
        // Arrange
        await SeedThreeEventsAsync();

        // Act
        var result = await Service.GetEventsAsync(
            new EventQuery { From = TestEventData.Mar5, To = TestEventData.Feb1 });

        // Assert
        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task FilterWithPagination_FiltersBeforePaginating()
    {
        // Arrange
        // Из 25 мероприятий фильтр "Мероприятие 1" даёт 10 (10–19);
        // после сортировки по дате вторая страница по 5 элементов начинается с "Мероприятие 15".
        var start = new DateTime(2026, 1, 1, 10, 0, 0);

        for (var i = 0; i < 25; i++)
        {
            await Service.CreateAsync(TestEventData.MakeEvent(
                $"Мероприятие {i + 1:00}", start.AddDays(i), start.AddDays(i).AddHours(2)));
        }

        var query = new EventQuery { Title = "Мероприятие 1", Page = 2, PageSize = 5 };

        // Act
        var result = await Service.GetEventsAsync(query);

        // Assert
        result.TotalCount.Should().Be(10);
        result.TotalPages.Should().Be(2);
        result.Items.Should().HaveCount(5);
        result.Items.First().Title.Should().Be("Мероприятие 15");
    }

    private async Task SeedThreeEventsAsync()
    {
        await Service.CreateAsync(TestEventData.DotNetConf());
        await Service.CreateAsync(TestEventData.PythonMeetup());
        await Service.CreateAsync(TestEventData.DotNetParty());
    }
}
