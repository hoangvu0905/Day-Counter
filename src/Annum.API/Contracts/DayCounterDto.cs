namespace Annum.API.Contracts;

/// <summary>
/// Wire representation of a day counter. On create, an empty <see cref="Id"/> is assigned a new
/// Guid; a client-supplied Guid is preserved (stable across offline → server sync).
/// </summary>
public sealed record DayCounterDto(
    Guid Id,
    string Title,
    DateTime TargetDate,
    string ColorHex,
    bool IncludeCurrentDay,
    bool CountDown,
    bool IsHiddenFromCalendar,
    bool StopCountingOnEncounter,
    bool IsPrimary,
    DateTime LastModifiedUtc);
