namespace Annum.Core.Models;

/// <summary>A date on the Vietnamese lunar calendar.</summary>
public sealed record LunarDate(int Day, int Month, int Year, bool IsLeapMonth);

/// <summary>A holiday resolved to a solar (Gregorian) date for a given year.</summary>
public sealed record Holiday(DateOnly Date, string Name, bool IsLunar);

/// <summary>
/// One rendered day in a calendar month: its solar date, lunar date, holiday/today flags,
/// and the counter index overlays computed by the encounter logic (Part 4).
/// </summary>
public sealed record CalendarDayCell
{
    public DateOnly SolarDate { get; init; }
    public int LunarDay { get; init; }
    public int LunarMonth { get; init; }
    public int LunarYear { get; init; }
    public bool IsLeapMonth { get; init; }
    public bool IsToday { get; init; }

    /// <summary>False for leading/trailing days that belong to the previous/next month.</summary>
    public bool IsCurrentMonth { get; init; }

    public bool IsHoliday { get; init; }
    public string? HolidayName { get; init; }

    /// <summary>Counter indices to render in this cell, each in its own color.</summary>
    public IReadOnlyList<CounterOverlay> Overlays { get; init; } = Array.Empty<CounterOverlay>();
}

/// <summary>A full month grid (typically 6 weeks × 7 days) honoring the configured start-of-week.</summary>
public sealed record CalendarMonth
{
    public int Year { get; init; }
    public int Month { get; init; }
    public DayOfWeek StartOfWeek { get; init; }
    public IReadOnlyList<IReadOnlyList<CalendarDayCell>> Weeks { get; init; }
        = Array.Empty<IReadOnlyList<CalendarDayCell>>();
}
