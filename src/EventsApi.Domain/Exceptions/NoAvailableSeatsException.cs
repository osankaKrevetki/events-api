namespace EventsApi.Domain.Exceptions;

/// <summary>
/// Доменное исключение: на мероприятии не осталось свободных мест.
/// Слой Presentation преобразует его в ответ 409 Conflict.
/// </summary>
public class NoAvailableSeatsException : Exception
{
    /// <summary>Сообщение об отсутствии мест.</summary>
    public const string DefaultMessage = "No available seats for this event";

    /// <summary>Создаёт исключение со стандартным сообщением.</summary>
    public NoAvailableSeatsException() : base(DefaultMessage)
    {
    }
}
