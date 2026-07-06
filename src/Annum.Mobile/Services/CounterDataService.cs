using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;
using Annum.Mobile.Widgets;
using Microsoft.Extensions.DependencyInjection;

namespace Annum.Mobile.Services;

public sealed class CounterDataService : ICounterDataService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MobileAuthService _auth;

    public CounterDataService(IServiceScopeFactory scopeFactory, MobileAuthService auth)
    {
        _scopeFactory = scopeFactory;
        _auth = auth;
    }

    public async Task<List<DayCounterItem>> GetCountersAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IDayCounterRepository>();
        var all = await repo.GetByUserAsync(_auth.UserId);
        return all.Where(c => c.SyncStatus != SyncStatus.PendingDelete).OrderBy(c => c.TargetDate).ToList();
    }

    public async Task<DayCounterItem?> GetPrimaryAsync()
        => (await GetCountersAsync()).FirstOrDefault(c => c.IsPrimary);

    public async Task SaveAsync(DayCounterItem item)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IDayCounterRepository>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var now = DateTime.UtcNow;
        var userId = _auth.UserId;

        var siblings = await repo.GetByUserAsync(userId);
        var existing = siblings.FirstOrDefault(c => c.Id == item.Id);
        var isNew = existing is null;

        var visibleOthers = siblings.Count(c => c.Id != item.Id && c.SyncStatus != SyncStatus.PendingDelete);
        if (isNew && visibleOthers == 0)
        {
            item.IsPrimary = true; // first counter is automatically primary
        }

        // Demote other primaries first (separate save) — the SQLite filtered unique index is checked per statement.
        if (item.IsPrimary)
        {
            var demoted = false;
            foreach (var c in siblings.Where(c => c.Id != item.Id && c.IsPrimary))
            {
                c.IsPrimary = false;
                c.LastModifiedUtc = now;
                if (c.SyncStatus == SyncStatus.Synced) c.SyncStatus = SyncStatus.PendingUpdate;
                repo.Update(c);
                demoted = true;
            }
            if (demoted) await uow.SaveChangesAsync();
        }

        if (isNew)
        {
            item.UserId = userId;
            item.LastModifiedUtc = now;
            item.SyncStatus = SyncStatus.PendingCreate;
            await repo.AddAsync(item);
        }
        else
        {
            existing!.Title = item.Title;
            existing.TargetDate = item.TargetDate;
            existing.ColorHex = item.ColorHex;
            existing.IncludeCurrentDay = item.IncludeCurrentDay;
            existing.CountDown = item.CountDown;
            existing.IsHiddenFromCalendar = item.IsHiddenFromCalendar;
            existing.StopCountingOnEncounter = item.StopCountingOnEncounter;
            existing.IsPrimary = item.IsPrimary;
            existing.LastModifiedUtc = now;
            existing.SyncStatus = existing.SyncStatus == SyncStatus.PendingCreate
                ? SyncStatus.PendingCreate
                : SyncStatus.PendingUpdate;
            repo.Update(existing);
        }

        await uow.SaveChangesAsync();
        await RefreshWidgetsAsync(repo, userId);
    }

    public async Task DeleteAsync(Guid id)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IDayCounterRepository>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var item = await repo.GetByIdAsync(id);
        if (item is null) return;

        if (item.SyncStatus == SyncStatus.PendingCreate)
        {
            repo.Remove(item); // never synced → drop outright
        }
        else
        {
            item.SyncStatus = SyncStatus.PendingDelete; // tombstone for the next sync
            item.LastModifiedUtc = DateTime.UtcNow;
            repo.Update(item);
        }

        await uow.SaveChangesAsync();
        await RefreshWidgetsAsync(repo, _auth.UserId);
    }

    public async Task<AppSettings> GetSettingsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IAppSettingsRepository>();
        return await repo.GetByUserAsync(_auth.UserId)
               ?? new AppSettings { Id = Guid.NewGuid(), UserId = _auth.UserId };
    }

    public async Task SaveSettingsAsync(AppSettings settings)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IAppSettingsRepository>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var existing = await repo.GetByUserAsync(_auth.UserId);
        if (existing is null)
        {
            settings.UserId = _auth.UserId;
            if (settings.Id == Guid.Empty) settings.Id = Guid.NewGuid();
            await repo.AddAsync(settings);
        }
        else
        {
            existing.StartOfWeek = settings.StartOfWeek;
            existing.Language = settings.Language;
            repo.Update(existing);
        }

        await uow.SaveChangesAsync();
    }

    private static async Task RefreshWidgetsAsync(IDayCounterRepository repo, Guid? userId)
    {
        var all = (await repo.GetByUserAsync(userId)).Where(c => c.SyncStatus != SyncStatus.PendingDelete).ToList();
        WidgetSnapshotStore.Save(all);
        WidgetUpdater.UpdateAll();
    }
}
