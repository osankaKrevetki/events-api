namespace EventsApi.Application.Ports;

/// <summary>
/// Порт единицы работы: фиксация всех отслеживаемых изменений одной транзакцией.
/// Определяется в Application; реализуется контекстом базы данных в Infrastructure.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Сохраняет изменения всех сущностей, отслеживаемых текущей единицей работы.</summary>
    /// <returns>Количество затронутых строк.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
