using Annum.Core.Contracts;

namespace Annum.Core.Interfaces;

/// <summary>
/// Server-side synchronization used by the API (Part 8). Applies a batch of client changes
/// scoped to one user: upsert-by-Guid (client Guid = server Guid, no remapping), honoring
/// <see cref="Enums.SyncStatus.PendingDelete"/>, with last-write-wins by LastModifiedUtc, and
/// preserving the single-primary invariant (the newest claimant wins).
/// </summary>
public interface IServerSyncService
{
    /// <summary>Applies the pushed changes and returns the user's authoritative snapshot.</summary>
    Task<SyncPullResponse> PushAsync(Guid userId, SyncPushRequest request, CancellationToken cancellationToken = default);

    /// <summary>Returns the user's items, optionally only those changed after <paramref name="since"/>.</summary>
    Task<SyncPullResponse> PullAsync(Guid userId, DateTime? since, CancellationToken cancellationToken = default);
}
