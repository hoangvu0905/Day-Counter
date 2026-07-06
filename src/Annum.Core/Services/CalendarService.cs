using Annum.Core.Entities;
using Annum.Core.Interfaces;
using Annum.Core.Models;

namespace Annum.Core.Services;

/// <summary>
/// Builds a calendar month grid enriched with lunar dates, holidays, and per-day counter
/// index overlays computed by the encounter logic (Part 4). Pure and deterministic.
/// </summary>
public sealed class CalendarService : ICalendarService
{
    private const int GridWeeks = 6;
    private const int DaysPerWeek = 7;

    private readonly IDateTimeProvider _clock;
    private readonly ILunarCalendarConverter _lunar;
    private readonly IHolidayProvider _holidays;
    private readonly IDayCountingService _counting;

    public CalendarService(
        IDateTimeProvider clock,
        ILunarCalendarConverter lunar,
        IHolidayProvider holidays,
        IDayCountingService counting)
    {
        _clock = clock;
        _lunar = lunar;
        _holidays = holidays;
        _counting = counting;
    }

    /// <inheritdoc />
    public CalendarMonth BuildMonth(int year, int month, IReadOnlyList<DayCounterItem> counters, AppSettings settings)
    {
        var firstOfMonth = new DateOnly(year, month, 1);

        // Slide back from the 1st to the configured start-of-week to align the grid.
        int startOffset = ((int)firstOfMonth.DayOfWeek - (int)settings.StartOfWeek + 7) % 7;
        var gridStart = firstOfMonth.AddDays(-startOffset);
        var gridEnd = gridStart.AddDays(GridWeeks * DaysPerWeek - 1);

        var holidayLookup = BuildHolidayLookup(gridStart, gridEnd, settings.Language);
        var prepared = PrepareCounters(counters);
        var today = _clock.Today;

        var weeks = new List<IReadOnlyList<CalendarDayCell>>(GridWeeks);
        var date = gridStart;
        for (int w = 0; w < GridWeeks; w++)
        {
            var week = new List<CalendarDayCell>(DaysPerWeek);
            for (int d = 0; d < DaysPerWeek; d++)
            {
                week.Add(BuildCell(date, year, month, today, holidayLookup, prepared, gridStart));
                date = date.AddDays(1);
            }
            weeks.Add(week);
        }

        return new CalendarMonth
        {
            Year = year,
            Month = month,
            StartOfWeek = settings.StartOfWeek,
            Weeks = weeks,
        };
    }

    /// <summary>A visible counter with its target date and (optional) stop-on-encounter boundary.</summary>
    private sealed record PreparedCounter(DayCounterItem Counter, DateOnly Target, DateOnly EndBoundary);

    private static IReadOnlyList<PreparedCounter> PrepareCounters(IReadOnlyList<DayCounterItem> counters)
    {
        // Hidden counters never contribute overlays (they still count in the tabs/widgets).
        var visible = counters
            .Where(c => !c.IsHiddenFromCalendar)
            .Select(c => (Counter: c, Target: DateOnly.FromDateTime(c.TargetDate)))
            .OrderBy(x => x.Target)
            .ThenByDescending(x => x.Counter.IsPrimary)
            .ThenBy(x => x.Counter.Id)
            .ToList();

        var distinctTargets = visible.Select(x => x.Target).Distinct().OrderBy(t => t).ToList();

        var prepared = new List<PreparedCounter>(visible.Count);
        foreach (var x in visible)
        {
            // A stop-on-encounter counter renders on the half-open interval [Target, nextTarget),
            // so the next counter takes over exactly on its own start day. Non-stopping counters
            // render forever forward (EndBoundary = MaxValue), coexisting with later counters.
            var endBoundary = DateOnly.MaxValue;
            if (x.Counter.StopCountingOnEncounter)
            {
                foreach (var t in distinctTargets)
                {
                    if (t > x.Target)
                    {
                        endBoundary = t;
                        break;
                    }
                }
            }

            prepared.Add(new PreparedCounter(x.Counter, x.Target, endBoundary));
        }

        return prepared;
    }

    private CalendarDayCell BuildCell(
        DateOnly date,
        int year,
        int month,
        DateOnly today,
        IReadOnlyDictionary<DateOnly, Holiday> holidayLookup,
        IReadOnlyList<PreparedCounter> counters,
        DateOnly gridStart)
    {
        var lunar = _lunar.SolarToLunar(date);
        holidayLookup.TryGetValue(date, out var holiday);

        var overlays = new List<CounterOverlay>();
        foreach (var pc in counters)
        {
            bool inForwardRegion = date >= pc.Target && date < pc.EndBoundary;
            bool inCountdownRegion = pc.Counter.CountDown && date < pc.Target && date >= gridStart;

            if (inForwardRegion || inCountdownRegion)
            {
                int index = _counting.GetIndexForDate(pc.Counter, date);
                overlays.Add(new CounterOverlay(
                    pc.Counter.Id, pc.Counter.Title, pc.Counter.ColorHex, index, pc.Counter.IsPrimary));
            }
        }

        // Primary counter first; within a group, insertion order (target-ascending) is preserved
        // because OrderBy is stable — giving deterministic, readable overlay rendering.
        var ordered = overlays.OrderByDescending(o => o.IsPrimary).ToList();

        return new CalendarDayCell
        {
            SolarDate = date,
            LunarDay = lunar.Day,
            LunarMonth = lunar.Month,
            LunarYear = lunar.Year,
            IsLeapMonth = lunar.IsLeapMonth,
            IsToday = date == today,
            IsCurrentMonth = date.Month == month && date.Year == year,
            IsHoliday = holiday is not null,
            HolidayName = holiday?.Name,
            Overlays = ordered,
        };
    }

    private IReadOnlyDictionary<DateOnly, Holiday> BuildHolidayLookup(DateOnly start, DateOnly end, string culture)
    {
        var map = new Dictionary<DateOnly, Holiday>();
        for (int y = start.Year; y <= end.Year; y++)
        {
            foreach (var holiday in _holidays.GetHolidays(y, culture))
            {
                if (holiday.Date >= start && holiday.Date <= end)
                {
                    map.TryAdd(holiday.Date, holiday);
                }
            }
        }
        return map;
    }
}
