using Annum.Core.Enums;

namespace Annum.Core.Entities;

/// <summary>
/// A personalized day counter — the focal domain entity of the application.
/// The counting and calendar-rendering rules are implemented by the domain
/// services (Parts 3–4); this type only holds state.
/// </summary>
public class DayCounterItem
{
    /// <summary>Client-generated primary key (stable across offline → server sync).</summary>
    public Guid Id { get; set; }

    /// <summary>Owner of the counter; null for anonymous/offline counters.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Human-readable title, e.g. "Wedding day".</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The anchor date the counter is measured from. Persisted as UTC midnight and
    /// treated as a calendar date by the counting/calendar logic.
    /// </summary>
    public DateTime TargetDate { get; set; }

    /// <summary>Display color as "#RRGGBB". Validated by <see cref="Common.ColorHex"/>.</summary>
    public string ColorHex { get; set; } = "#2196F3";

    /// <summary>When true the count starts at 1 on <see cref="TargetDate"/>; when false it starts at 0.</summary>
    public bool IncludeCurrentDay { get; set; }

    /// <summary>When true, days before <see cref="TargetDate"/> render negative counts (−1, −2, …).</summary>
    public bool CountDown { get; set; }

    /// <summary>When true, the counter is not rendered on the calendar (still counts in tabs/widgets).</summary>
    public bool IsHiddenFromCalendar { get; set; }

    /// <summary>
    /// When true, the counter stops rendering its index where the next counter begins
    /// (see the encounter/overlay logic in Part 4).
    /// </summary>
    public bool StopCountingOnEncounter { get; set; }

    /// <summary>The single global primary counter shown on the Total Days / Date Breakdown tabs.</summary>
    public bool IsPrimary { get; set; }

    /// <summary>Last modification time in UTC; used for last-write-wins sync (Part 8).</summary>
    public DateTime LastModifiedUtc { get; set; }

    /// <summary>Offline synchronization state on the current device.</summary>
    public SyncStatus SyncStatus { get; set; } = SyncStatus.Synced;
}
