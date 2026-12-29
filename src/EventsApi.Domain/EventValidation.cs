namespace EventsApi.Domain;

/// <summary>
/// Единые правила валидации мероприятия. Используются DTO слоя Application
/// и use case'ами, чтобы лимиты и тексты ошибок не расходились.
/// </summary>
public static class EventValidation
{
    /// <summary>Максимальная длина названия мероприятия.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Максимальная длина описания мероприятия.</summary>
    public const int DescriptionMaxLength = 2000;

    /// <summary>Сообщение о пустом названии.</summary>
    public const string TitleRequiredMessage = "Название мероприятия (Title) обязательно.";

    /// <summary>Сообщение о слишком длинном названии.</summary>
    public const string TitleTooLongMessage = "Название мероприятия (Title) не должно быть длиннее 200 символов.";

    /// <summary>Сообщение о слишком длинном описании.</summary>
    public const string DescriptionTooLongMessage = "Описание мероприятия (Description) не должно быть длиннее 2000 символов.";

    /// <summary>Сообщение о дате окончания не позже даты начала.</summary>
    public const string EndBeforeStartMessage = "Дата окончания (EndAt) должна быть позже даты начала (StartAt).";

    /// <summary>Сообщение о некорректном количестве мест.</summary>
    public const string TotalSeatsInvalidMessage = "Общее количество мест (TotalSeats) должно быть больше нуля.";

    /// <summary>
    /// Проверяет название: не пустое после обрезки пробелов и не длиннее <see cref="TitleMaxLength"/>.
    /// </summary>
    /// <returns>Текст ошибки или <c>null</c>, если название корректно.</returns>
    public static string? GetTitleError(string? title)
    {
        var trimmed = title?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return TitleRequiredMessage;
        }

        if (trimmed.Length > TitleMaxLength)
        {
            return TitleTooLongMessage;
        }

        return null;
    }

    /// <summary>Дата окончания должна быть строго позже даты начала.</summary>
    public static bool IsEndAfterStart(DateTime startAt, DateTime endAt) => endAt > startAt;

    /// <summary>
    /// Проверяет описание: если задано, не длиннее <see cref="DescriptionMaxLength"/>
    /// (совпадает с ограничением колонки в базе).
    /// </summary>
    /// <returns>Текст ошибки или <c>null</c>, если описание корректно.</returns>
    public static string? GetDescriptionError(string? description) =>
        description is { Length: > DescriptionMaxLength } ? DescriptionTooLongMessage : null;

    /// <summary>Общее количество мест должно быть положительным числом.</summary>
    public static bool IsValidTotalSeats(int totalSeats) => totalSeats > 0;

    /// <summary>
    /// Приводит дату к UTC: даты без зоны (Kind=Unspecified) трактуются как UTC.
    /// Слой хранения (PostgreSQL, timestamptz) отказывается писать даты с Kind=Unspecified/Local.
    /// </summary>
    public static DateTime AsUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
}
