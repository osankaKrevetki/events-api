namespace EventsApi.Tests;

/// <summary>
/// Стаб TimeProvider с управляемым временем: стартовое значение задаётся в конструкторе,
/// затем сдвигается через <see cref="Advance"/>. Позволяет проверять точные значения времени.
/// </summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;

    /// <summary>Создаёт провайдер с фиксированным стартовым временем (UTC).</summary>
    public FixedTimeProvider(DateTime startUtc)
    {
        _utcNow = new DateTimeOffset(DateTime.SpecifyKind(startUtc, DateTimeKind.Utc));
    }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _utcNow;

    /// <summary>Сдвигает текущее время вперёд.</summary>
    public void Advance(TimeSpan forward) => _utcNow += forward;
}
