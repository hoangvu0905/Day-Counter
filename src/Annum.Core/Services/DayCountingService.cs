using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;
using Annum.Core.Models;

namespace Annum.Core.Services;

/// <summary>
/// Day-counting math for a single counter (Part 3). Pure and deterministic — the current
/// date comes exclusively from <see cref="IDateTimeProvider"/>.
/// </summary>
public sealed class DayCountingService : IDayCountingService
{
    private readonly IDateTimeProvider _clock;

    public DayCountingService(IDateTimeProvider clock) => _clock = clock;

    /// <inheritdoc />
    public int GetIndexForDate(DayCounterItem counter, DateOnly date)
    {
        var target = DateOnly.FromDateTime(counter.TargetDate);
        int dayDelta = date.DayNumber - target.DayNumber;

        // Forward (date >= target): the target day is 1 when IncludeCurrentDay, otherwise 0.
        // Backward (date < target): the raw negative delta (−1, −2, …). Whether a backward
        // index is actually rendered is decided by CountDown in the calendar engine (Part 4).
        return dayDelta >= 0
            ? dayDelta + (counter.IncludeCurrentDay ? 1 : 0)
            : dayDelta;
    }

    /// <inheritdoc />
    public CountResult GetCountForToday(DayCounterItem counter)
    {
        var today = _clock.Today;
        var target = DateOnly.FromDateTime(counter.TargetDate);

        if (today == target)
        {
            int index = counter.IncludeCurrentDay ? 1 : 0;
            return new CountResult(index, CountDirection.Today, "Today");
        }

        if (today > target)
        {
            int passed = GetIndexForDate(counter, today);
            return new CountResult(passed, CountDirection.Passed, $"{passed} {DayWord(passed)} passed");
        }

        int remaining = target.DayNumber - today.DayNumber;
        return new CountResult(remaining, CountDirection.Remaining, $"{remaining} {DayWord(remaining)} left");
    }

    /// <inheritdoc />
    public DateBreakdown GetBreakdown(DayCounterItem counter)
    {
        var today = _clock.Today;
        var target = DateOnly.FromDateTime(counter.TargetDate);
        var (start, end) = today <= target ? (today, target) : (target, today);

        // Peel off whole years, then whole months, then remaining days. AddYears/AddMonths
        // clamp to valid month lengths, so leap years and differing month lengths are handled
        // correctly without manual borrow arithmetic.
        int years = 0;
        while (start.AddYears(years + 1) <= end) years++;
        var afterYears = start.AddYears(years);

        int months = 0;
        while (afterYears.AddMonths(months + 1) <= end) months++;
        var afterMonths = afterYears.AddMonths(months);

        int days = end.DayNumber - afterMonths.DayNumber;
        int totalDays = end.DayNumber - start.DayNumber;

        return new DateBreakdown(years, months, days, totalDays);
    }

    private static string DayWord(int n) => Math.Abs(n) == 1 ? "day" : "days";
}
