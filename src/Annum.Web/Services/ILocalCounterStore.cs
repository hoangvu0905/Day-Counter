using Annum.Core.Entities;

namespace Annum.Web.Services;

/// <summary>
/// Offline-first counter storage backed by browser localStorage. The UI always reads/writes
/// here; the sync service (Part 8) pushes/pulls with the API. Deleted-but-not-yet-synced rows
/// are kept as tombstones (SyncStatus = PendingDelete) so deletions propagate on the next sync.
/// </summary>
public interface ILocalCounterStore
{
    /// <summary>Visible counters for the UI (excludes delete tombstones).</summary>
    Task<List<DayCounterItem>> GetAllAsync();

    Task<DayCounterItem?> GetPrimaryAsync();

    /// <summary>Insert/update a counter (enforces first-auto-primary and single-primary locally).</summary>
    Task SaveAsync(DayCounterItem item);

    Task DeleteAsync(Guid id);

    Task<AppSettings> GetSettingsAsync();

    Task SaveSettingsAsync(AppSettings settings);

    // --- Sync support (raw list includes tombstones) ---
    Task<List<DayCounterItem>> GetRawAsync();

    Task SaveRawAsync(List<DayCounterItem> items);
}
