using EventsApi.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace EventsApi.IntegrationTests;

/// <summary>
/// Проверка схемы, которую создают миграции EF Core: таблицы, ограничения и связь.
/// </summary>
[Collection("postgres")]
public sealed class MigrationTests
{
    private readonly DatabaseFixture _fixture;

    public MigrationTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migrate_CreatesEventsAndBookingsTables()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        await using var connection = await OpenConnectionAsync(context);

        // Act
        var tables = await Sql.QueryAsync(connection, @"
            SELECT table_name FROM information_schema.tables
            WHERE table_schema = 'public' AND table_type = 'BASE TABLE'
            ORDER BY table_name");

        // Assert
        tables.Should().Contain("events");
        tables.Should().Contain("bookings");
        tables.Should().Contain("__EFMigrationsHistory", "история миграций EF Core");
    }

    [Fact]
    public async Task Migrate_EventsTitleIsRequiredWithMaxLength200()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        await using var connection = await OpenConnectionAsync(context);

        // Act
        var title = await Sql.ScalarAsync(connection, @"
            SELECT is_nullable || ':' || data_type || ':' || character_maximum_length
            FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'events' AND column_name = 'title'");

        var totalSeats = await Sql.ScalarAsync(connection, @"
            SELECT is_nullable || ':' || data_type
            FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'events' AND column_name = 'total_seats'");

        // Assert
        title.Should().Be("NO:character varying:200");
        totalSeats.Should().Be("NO:integer");
    }

    [Fact]
    public async Task Migrate_BookingStatusIsStoredAsStringWithMaxLength16()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        await using var connection = await OpenConnectionAsync(context);

        // Act
        var status = await Sql.ScalarAsync(connection, @"
            SELECT is_nullable || ':' || data_type || ':' || character_maximum_length
            FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'bookings' AND column_name = 'status'");

        var eventId = await Sql.ScalarAsync(connection, @"
            SELECT is_nullable
            FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'bookings' AND column_name = 'event_id'");

        // Assert
        status.Should().Be("NO:character varying:16");
        eventId.Should().Be("NO");
    }

    [Fact]
    public async Task Migrate_BookingsReferenceEventsWithCascadeForeignKey()
    {
        // Arrange
        await using var context = await _fixture.CreateMigratedContextAsync();
        await using var connection = await OpenConnectionAsync(context);

        // Act
        var foreignKey = await Sql.ScalarAsync(connection, @"
            SELECT ref.relname || ':' || c.confdeltype::text || ':' || c.conname
            FROM pg_constraint c
            JOIN pg_class dep ON dep.oid = c.conrelid
            JOIN pg_class ref ON ref.oid = c.confrelid
            JOIN pg_namespace ns ON ns.oid = dep.relnamespace
            WHERE c.contype = 'f' AND ns.nspname = 'public' AND dep.relname = 'bookings'");

        // Assert
        // 'c' = ON DELETE CASCADE: брони удаляются вместе с мероприятием.
        foreignKey.Should().Be("events:c:fk_bookings_event_id_events_id");
    }

    private static async Task<NpgsqlConnection> OpenConnectionAsync(AppDbContext context)
    {
        var connection = (NpgsqlConnection)context.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        return connection;
    }
}
