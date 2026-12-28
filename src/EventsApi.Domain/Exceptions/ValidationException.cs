namespace EventsApi.Domain.Exceptions;

/// <summary>
/// Доменное исключение: некорректные входные данные, нарушение бизнес-правил ввода.
/// Слой Presentation преобразует его в ответ 400 Bad Request.
/// </summary>
public class ValidationException : Exception
{
    /// <summary>Создаёт исключение с текстом ошибки валидации.</summary>
    public ValidationException(string message) : base(message)
    {
    }
}
