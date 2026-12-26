namespace EventsApi.DataAccess;

/// <summary>
/// Единица работы: фиксация всех отслеживаемых изменений одной транзакцией.
/// Реализуется AppDbContext; сервисы зависят только от интерфейса и не касаются DbContext.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Сохраняет изменения всех сущностей, отслеживаемых текущим контекстом.</summary>
    /// <returns>Количество затронутых строк.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
