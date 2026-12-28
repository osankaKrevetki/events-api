using EventsApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace EventsApi.IntegrationTests;

/// <summary>
/// Один контейнер PostgreSQL на всю коллекцию тестов. Строка подключения берётся
/// из контейнера (случайный порт). Изоляция тестов: каждый тест получает собственную
/// чистую базу — CREATE DATABASE с уникальным именем, схема создаётся миграциями EF Core.
/// Удалять базу не нужно: контейнер одноразовый, порядок запуска тестов не влияет.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    /// <summary>База текущего теста; коллекция тестов выполняется последовательно.</summary>
    private string? _currentDatabase;

    /// <summary>Строка подключения из запущенного контейнера.</summary>
    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public async Task DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Чистая база со схемой из миграций EF Core — для текущего теста.</summary>
    public async Task<AppDbContext> CreateMigratedContextAsync()
    {
        var databaseName = $"events_{Guid.NewGuid():N}";
        _currentDatabase = databaseName;

        await using (var admin = new NpgsqlConnection(AdminConnectionString))
        {
            await admin.OpenAsync();

            await using var command = admin.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{databaseName}\"";
            await command.ExecuteNonQueryAsync();
        }

        var context = CreateContext();
        await context.Database.MigrateAsync();

        return context;
    }

    /// <summary>Контекст поверх базы текущего теста — для проверок после фиксации изменений.</summary>
    public AppDbContext CreateContext()
    {
        if (_currentDatabase is null)
        {
            throw new InvalidOperationException(
                "Сначала вызовите CreateMigratedContextAsync — база создаётся на тест.");
        }

        var builder = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Database = _currentDatabase
        };

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(builder.ConnectionString)
            .Options;

        return new AppDbContext(options);
    }

    private string AdminConnectionString => new NpgsqlConnectionStringBuilder(ConnectionString)
    {
        Database = "postgres"
    }.ConnectionString;
}

/// <summary>Все интеграционные тесты делят один контейнер PostgreSQL.</summary>
[CollectionDefinition("postgres")]
public sealed class PostgresCollection : ICollectionFixture<DatabaseFixture>;
