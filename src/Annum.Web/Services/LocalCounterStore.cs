using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;
using Blazored.LocalStorage;

namespace Annum.Web.Services;

public sealed class LocalCounterStore : ILocalCounterStore
{
    private const string CountersKey = "annum.counters";
    private const string SettingsKey = "annum.settings";

    private readonly ILocalStorageService _storage;
    private readonly IDateTimeProvider _clock;

    public LocalCounterStore(ILocalStorageService storage, IDateTimeProvider clock)
    {
        _storage = storage;
        _clock = clock;
    }

    public async Task<List<DayCounterItem>> GetAllAsync()
    {
        var all = await GetRawAsync();
        return all.Where(c => c.SyncStatus != SyncStatus.PendingDelete).ToList();
    }

    public async Task<DayCounterItem?> GetPrimaryAsync()
    {
        var all = await GetAllAsync();
        return all.FirstOrDefault(c => c.IsPrimary);
    }

    public async Task SaveAsync(DayCounterItem item)
    {
        var all = await GetRawAsync();
        var existing = all.FirstOrDefault(c => c.Id == item.Id);
        var isNew = existing is null;

        var visibleCount = all.Count(c => c.SyncStatus != SyncStatus.PendingDelete && c.Id != item.Id);
        if (isNew && visibleCount == 0)
        {
            item.IsPrimary = true; // the very first counter is automatically primary
        }

        item.LastModifiedUtc = _clock.UtcNow.UtcDateTime;
        item.SyncStatus = isNew
            ? SyncStatus.PendingCreate
            : (existing!.SyncStatus == SyncStatus.PendingCreate ? SyncStatus.PendingCreate : SyncStatus.PendingUpdate);

        // Preserve the single-primary invariant locally.
        if (item.IsPrimary)
        {
            foreach (var other in all.Where(c => c.Id != item.Id && c.IsPrimary))
            {
                other.IsPrimary = false;
                other.LastModifiedUtc = item.LastModifiedUtc;
                if (other.SyncStatus == SyncStatus.Synced)
                {
                    other.SyncStatus = SyncStatus.PendingUpdate;
                }
            }
        }

        all.RemoveAll(c => c.Id == item.Id);
        all.Add(item);
        await SaveRawAsync(all);
    }

    public async Task DeleteAsync(Guid id)
    {
        var all = await GetRawAsync();
        var item = all.FirstOrDefault(c => c.Id == id);
        if (item is null)
        {
            return;
        }

        if (item.SyncStatus == SyncStatus.PendingCreate)
        {
            all.RemoveAll(c => c.Id == id); // never synced → drop outright
        }
        else
        {
            item.SyncStatus = SyncStatus.PendingDelete; // tombstone until next sync
            item.LastModifiedUtc = _clock.UtcNow.UtcDateTime;
        }

        await SaveRawAsync(all);
    }

    public async Task<AppSettings> GetSettingsAsync()
        => await _storage.GetItemAsync<AppSettings>(SettingsKey) ?? new AppSettings { Id = Guid.NewGuid() };

    public Task SaveSettingsAsync(AppSettings settings) => _storage.SetItemAsync(SettingsKey, settings).AsTask();

    public async Task<List<DayCounterItem>> GetRawAsync()
        => await _storage.GetItemAsync<List<DayCounterItem>>(CountersKey) ?? new List<DayCounterItem>();

    public Task SaveRawAsync(List<DayCounterItem> items) => _storage.SetItemAsync(CountersKey, items).AsTask();
}
