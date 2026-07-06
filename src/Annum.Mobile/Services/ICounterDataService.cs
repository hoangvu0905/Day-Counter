using Annum.Core.Entities;

namespace Annum.Mobile.Services;

/// <summary>
/// Data access for the app UI (and the source of the widget snapshot). Wraps the local EF
/// repositories, enforces first-auto-primary and single-primary, and refreshes widgets on change.
/// </summary>
public interface ICounterDataService
{
    Task<List<DayCounterItem>> GetCountersAsync();
    Task<DayCounterItem?> GetPrimaryAsync();
    Task SaveAsync(DayCounterItem item);
    Task DeleteAsync(Guid id);
    Task<AppSettings> GetSettingsAsync();
    Task SaveSettingsAsync(AppSettings settings);
}
