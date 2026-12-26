using Npgsql;

namespace EventsApi.IntegrationTests;

/// <summary>
/// Простейшие raw-SQL запросы для проверки схемы, созданной миграциями.
/// </summary>
internal static class Sql
{
    /// <summary>Возвращает значения первого столбца всех строк.</summary>
    public static async Task<List<string>> QueryAsync(NpgsqlConnection connection, string query)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = query;

        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();

        while (await reader.ReadAsync())
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    /// <summary>Возвращает единственное скалярное значение.</summary>
    public static async Task<string?> ScalarAsync(NpgsqlConnection connection, string query)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = query;

        var value = await command.ExecuteScalarAsync();

        return value?.ToString();
    }
}
