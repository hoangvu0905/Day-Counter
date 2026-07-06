using System.Net.Http.Json;
using Annum.Core.Contracts;
using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;
using Annum.Core.Models;
using Annum.Infrastructure.Persistence;
using Annum.Mobile.Widgets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Annum.Mobile.Services;

/// <summary>
/// Client-side sync (Part 8 contract) over the local EF SQLite DB: stamp anonymous rows with the
/// user id, push pending changes to /api/sync, then replace local with the authoritative snapshot.
/// </summary>
public sealed class MobileSyncService : ISyncService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly HttpClient _http;

    public MobileSyncService(IServiceScopeFactory scopeFactory, HttpClient http)
    {
        _scopeFactory = scopeFactory;
        _http = http;
    }

    public async Task<SyncResult> SyncAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AnnumDbContext>();

        var locals = await db.DayCounters.ToListAsync(cancellationToken);

        // 1. Adopt anonymous rows into the account.
        foreach (var c in locals.Where(c => c.UserId is null))
        {
            c.UserId = userId;
            if (c.SyncStatus == SyncStatus.Synced)
            {
                c.SyncStatus = SyncStatus.PendingCreate;
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        // 2. Push everything not yet synced.
        var pending = locals.Where(c => c.SyncStatus != SyncStatus.Synced).Select(c => c.ToSyncDto()).ToList();
        var response = await _http.PostAsJsonAsync("api/sync", new SyncPushRequest(pending), cancellationToken);
        response.EnsureSuccessStatusCode();
        var snapshot = await response.Content.ReadFromJsonAsync<SyncPullResponse>(cancellationToken)
                       ?? new SyncPullResponse(Array.Empty<SyncItemDto>(), DateTime.UtcNow);

        // 3. Replace local with the server's authoritative snapshot.
        db.DayCounters.RemoveRange(await db.DayCounters.ToListAsync(cancellationToken));
        await db.SaveChangesAsync(cancellationToken);

        foreach (var dto in snapshot.Items)
        {
            var entity = new DayCounterItem { Id = dto.Id, UserId = userId };
            dto.ApplyTo(entity);
            db.DayCounters.Add(entity);
        }
        await db.SaveChangesAsync(cancellationToken);

        // 4. Refresh home-screen widgets.
        WidgetSnapshotStore.Save(await db.DayCounters.ToListAsync(cancellationToken));
        WidgetUpdater.UpdateAll();

        return new SyncResult(pending.Count, snapshot.Items.Count, 0, snapshot.ServerTimeUtc);
    }
}
