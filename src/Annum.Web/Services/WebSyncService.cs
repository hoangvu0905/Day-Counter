using System.Net.Http.Json;
using Annum.Core.Contracts;
using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;
using Annum.Core.Models;

namespace Annum.Web.Services;

/// <summary>
/// Client-side sync (Part 8 contract). Stamps anonymous rows with the user id, pushes pending
/// changes to /api/sync, and replaces the local store with the server's authoritative snapshot.
/// </summary>
public sealed class WebSyncService : ISyncService
{
    private readonly HttpClient _http;
    private readonly ILocalCounterStore _store;

    public WebSyncService(HttpClient http, ILocalCounterStore store)
    {
        _http = http;
        _store = store;
    }

    public async Task<SyncResult> SyncAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var raw = await _store.GetRawAsync();

        // 1. Adopt anonymous rows into the signed-in account and mark them for upload.
        foreach (var counter in raw.Where(c => c.UserId is null))
        {
            counter.UserId = userId;
            if (counter.SyncStatus == SyncStatus.Synced)
            {
                counter.SyncStatus = SyncStatus.PendingCreate;
            }
        }

        // 2. Push everything not yet synced (creates, updates, delete tombstones).
        var pending = raw.Where(c => c.SyncStatus != SyncStatus.Synced).Select(c => c.ToSyncDto()).ToList();

        var response = await _http.PostAsJsonAsync("api/sync", new SyncPushRequest(pending), cancellationToken);
        response.EnsureSuccessStatusCode();

        var snapshot = await response.Content.ReadFromJsonAsync<SyncPullResponse>(cancellationToken)
                       ?? new SyncPullResponse(Array.Empty<SyncItemDto>(), DateTime.UtcNow);

        // 3. Replace local state with the server's authoritative snapshot (all Synced).
        var merged = snapshot.Items.Select(dto => ToEntity(dto, userId)).ToList();
        await _store.SaveRawAsync(merged);

        return new SyncResult(pending.Count, merged.Count, 0, snapshot.ServerTimeUtc);
    }

    private static DayCounterItem ToEntity(SyncItemDto dto, Guid userId)
    {
        var entity = new DayCounterItem { Id = dto.Id, UserId = userId };
        dto.ApplyTo(entity); // sets fields and SyncStatus = Synced
        return entity;
    }
}
