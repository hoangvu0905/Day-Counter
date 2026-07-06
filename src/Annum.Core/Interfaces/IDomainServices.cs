using Annum.Core.Entities;
using Annum.Core.Models;

namespace Annum.Core.Interfaces;

/// <summary>Day-counting math for a single counter (Part 3).</summary>
public interface IDayCountingService
{
    /// <summary>The index a counter shows on a given date (see counting semantics in Part 3).</summary>
    int GetIndexForDate(DayCounterItem counter, DateOnly date);

    /// <summary>The headline count for the counter relative to today.</summary>
    CountResult GetCountForToday(DayCounterItem counter);

    /// <summary>Calendar-aware Years/Months/Days breakdown between the counter's target and today.</summary>
    DateBreakdown GetBreakdown(DayCounterItem counter);
}

/// <summary>Builds a calendar month with lunar dates, holidays, and counter overlays (Part 4).</summary>
public interface ICalendarService
{
    CalendarMonth BuildMonth(int year, int month, IReadOnlyList<DayCounterItem> counters, AppSettings settings);
}

/// <summary>
/// Client-side offline ↔ server synchronization (Part 8). Implementations (Blazor WASM / MAUI)
/// perform the following merge contract:
/// <list type="number">
///   <item>On login, stamp all local anonymous rows with the signed-in user id and mark them Pending.</item>
///   <item>Push pending changes to the server (see <see cref="IServerSyncService"/>); the server
///         upserts by Guid and honors <see cref="Enums.SyncStatus.PendingDelete"/>.</item>
///   <item>Pull server changes (optionally "since" the last sync time).</item>
///   <item>Reconcile locally with last-write-wins by <see cref="DayCounterItem.LastModifiedUtc"/>,
///         mark reconciled rows Synced, and keep a single primary (the server is authoritative).</item>
/// </list>
/// </summary>
public interface ISyncService
{
    Task<SyncResult> SyncAsync(Guid userId, CancellationToken cancellationToken = default);
}
