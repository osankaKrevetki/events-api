namespace EventsApi.Domain.Exceptions;

/// <summary>
/// Доменное исключение: запрошенный ресурс не найден.
/// Слой Presentation преобразует его в ответ 404 Not Found.
/// </summary>
public class NotFoundException : Exception
{
    /// <summary>Создаёт исключение с сообщением о ненайденном ресурсе.</summary>
    public NotFoundException(string message) : base(message)
    {
    }
}
