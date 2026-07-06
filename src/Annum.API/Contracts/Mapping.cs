using Annum.Core.Entities;

namespace Annum.API.Contracts;

/// <summary>Manual entity ↔ DTO mapping (no mapping library — keeps it explicit and trimmable).</summary>
public static class Mapping
{
    public static DayCounterDto ToDto(this DayCounterItem c) => new(
        c.Id,
        c.Title,
        c.TargetDate,
        c.ColorHex,
        c.IncludeCurrentDay,
        c.CountDown,
        c.IsHiddenFromCalendar,
        c.StopCountingOnEncounter,
        c.IsPrimary,
        c.LastModifiedUtc);

    public static AppSettingsDto ToDto(this AppSettings s) => new(s.StartOfWeek, s.Language);
}
