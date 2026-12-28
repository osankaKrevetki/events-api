using EventsApi.Domain;
using EventsApi.Application.Ports;
using EventsApi.Infrastructure.Persistence;
using EventsApi.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace EventsApi.IntegrationTests;

/// <summary>
/// Интеграционные тесты репозитория мероприятий на реальном PostgreSQL.
/// </summary>
[Collection("postgres")]
public sealed class EventRepositoryTests
{
    private readonly DatabaseFixture _fixture;

    public EventRepositoryTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ThenFindAsync_ReturnsSavedEvent()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);
        var added = TestData.DotNetConf();

        // Act
        await repository.AddAsync(added);
        await context.SaveChangesAsync();

        // Assert — чтение свежим контекстом, чтобы увидеть именно базу
        await using var verification = _fixture.CreateContext();
        var found = await new EventRepository(verification).FindAsync(added.Id);

        found.Should().NotBeNull();
        found!.Title.Should().Be("DotNet Conf");
        found.Description.Should().Be("Конференция по .NET");
        found.TotalSeats.Should().Be(100);
        found.AvailableSeats.Should().Be(100);
        found.StartAt.Should().Be(TestData.Jan10);
        found.EndAt.Should().Be(TestData.Jan12);
    }

    [Fact]
    public async Task FindAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);

        // Act
        var found = await repository.FindAsync(Guid.NewGuid());

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task FindTrackedAsync_MutationSavedViaUnitOfWork()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);
        var added = TestData.MakeEvent(totalSeats: 5);
        await repository.AddAsync(added);
        await context.SaveChangesAsync();

        // Act
        var tracked = (await repository.FindTrackedAsync(added.Id))!;
        tracked.TryReserveSeats(2).Should().BeTrue();
        await context.SaveChangesAsync();

        // Assert
        await using var verification = _fixture.CreateContext();
        var found = await new EventRepository(verification).FindAsync(added.Id);
        found!.AvailableSeats.Should().Be(3);
    }

    [Fact]
    public async Task FindTrackedAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);

        // Act
        var found = await repository.FindTrackedAsync(Guid.NewGuid());

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task Remove_DeletesEventFromDatabase()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);
        var added = TestData.DotNetConf();
        await repository.AddAsync(added);
        await context.SaveChangesAsync();

        // Act
        var tracked = (await repository.FindTrackedAsync(added.Id))!;
        repository.Remove(tracked);
        await context.SaveChangesAsync();

        // Assert
        await using var verification = _fixture.CreateContext();
        var found = await new EventRepository(verification).FindAsync(added.Id);
        found.Should().BeNull();
    }

    [Fact]
    public async Task GetPageAsync_NoFilters_ReturnsAllOrderedByStartAt()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);
        await SeedAsync(repository, context,
            TestData.DotNetParty(), TestData.DotNetConf(), TestData.PythonMeetup());

        // Act
        var result = await repository.GetPageAsync(new EventPageQuery());

        // Assert
        result.TotalCount.Should().Be(3);
        result.Items.Select(e => e.Title)
            .Should().Equal("DotNet Conf", "Python Meetup", "dotnet party");
    }

    [Fact]
    public async Task GetPageAsync_TitleFilter_IsCaseInsensitiveAndPartial()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);
        await SeedAsync(repository, context,
            TestData.DotNetConf(), TestData.PythonMeetup(), TestData.DotNetParty());

        // Act — UPPER транслируется в SQL реального PostgreSQL
        var result = await repository.GetPageAsync(new EventPageQuery { Title = "dotnet" });

        // Assert
        result.TotalCount.Should().Be(2);
        result.Items.Select(e => e.Title).Should().Contain("DotNet Conf").And.Contain("dotnet party");
    }

    [Fact]
    public async Task GetPageAsync_FromFilter_IncludesEventStartingExactlyAtBoundary()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);
        await SeedAsync(repository, context,
            TestData.DotNetConf(), TestData.PythonMeetup(), TestData.DotNetParty());

        // Act
        var result = await repository.GetPageAsync(new EventPageQuery { From = TestData.Feb1 });

        // Assert
        result.Items.Select(e => e.Title).Should().Contain("Python Meetup").And.Contain("dotnet party");
        result.Items.Should().NotContain(e => e.Title == "DotNet Conf");
    }

    [Fact]
    public async Task GetPageAsync_ToFilter_IncludesEventEndingExactlyAtBoundary()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);
        await SeedAsync(repository, context,
            TestData.DotNetConf(), TestData.PythonMeetup(), TestData.DotNetParty());

        // Act
        var result = await repository.GetPageAsync(new EventPageQuery { To = TestData.Feb3 });

        // Assert
        result.Items.Select(e => e.Title).Should().Contain("DotNet Conf").And.Contain("Python Meetup");
        result.Items.Should().NotContain(e => e.Title == "dotnet party");
    }

    [Fact]
    public async Task GetPageAsync_CombinedFilters_WorkTogetherAsLogicalAnd()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);
        await SeedAsync(repository, context,
            TestData.DotNetConf(), TestData.PythonMeetup(), TestData.DotNetParty());

        // Act
        var result = await repository.GetPageAsync(
            new EventPageQuery { Title = "dotnet", From = TestData.Feb1, To = TestData.Mar6 });

        // Assert
        result.Items.Single().Title.Should().Be("dotnet party");
    }

    [Fact]
    public async Task GetPageAsync_Pagination_SkipsAndLimitsCorrectly()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        var repository = new EventRepository(context);

        var start = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        for (var i = 0; i < 25; i++)
        {
            await repository.AddAsync(TestData.MakeEvent(
                $"Мероприятие {i + 1:00}", start.AddDays(i), start.AddDays(i).AddHours(2)));
        }

        await context.SaveChangesAsync();

        // Act
        var secondPage = await repository.GetPageAsync(new EventPageQuery { Page = 2, PageSize = 7 });
        var beyondLast = await repository.GetPageAsync(new EventPageQuery { Page = 9, PageSize = 7 });

        // Assert
        secondPage.TotalCount.Should().Be(25);
        secondPage.Items.Should().HaveCount(7);
        secondPage.Items.First().Title.Should().Be("Мероприятие 08");

        beyondLast.Items.Should().BeEmpty();
        beyondLast.TotalCount.Should().Be(25);
    }

    private static async Task SeedAsync(
        EventRepository repository, IUnitOfWork unitOfWork, params Event[] events)
    {
        foreach (var @event in events)
        {
            await repository.AddAsync(@event);
        }

        await unitOfWork.SaveChangesAsync();
    }
}
