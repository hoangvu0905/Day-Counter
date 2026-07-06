using Annum.Core.Enums;

namespace Annum.Core.Models;

/// <summary>
/// A calendar-aware breakdown of the distance between two dates. Magnitude only;
/// the direction (passed/remaining) is reported separately by the counting service.
/// </summary>
public sealed record DateBreakdown(int Years, int Months, int Days, int TotalDays)
{
    /// <summary>
    /// Renders an English, human-readable string such as "1 year, 4 months, 15 days".
    /// Zero-valued parts are omitted; an all-zero breakdown renders "0 days".
    /// </summary>
    public override string ToString()
    {
        var parts = new List<string>(3);
        if (Years > 0) parts.Add($"{Years} year{(Years == 1 ? "" : "s")}");
        if (Months > 0) parts.Add($"{Months} month{(Months == 1 ? "" : "s")}");
        if (Days > 0) parts.Add($"{Days} day{(Days == 1 ? "" : "s")}");
        return parts.Count == 0 ? "0 days" : string.Join(", ", parts);
    }
}

/// <summary>The headline count for a single counter relative to today.</summary>
public sealed record CountResult(int TotalDays, CountDirection Direction, string DisplayText);

/// <summary>A single counter's index to render inside one calendar cell, in its own color.</summary>
public sealed record CounterOverlay(Guid CounterId, string Title, string ColorHex, int Index, bool IsPrimary);
