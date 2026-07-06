using Annum.Core.Contracts;
using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;

namespace Annum.Infrastructure.Sync;

/// <summary>
/// Server-side sync (Part 8). Upsert-by-Guid with last-write-wins, PendingDelete honored, and
/// single-primary reconciliation (newest wins). All work is scoped to one authenticated user.
/// </summary>
public sealed class ServerSyncService : IServerSyncService
{
    private readonly IDayCounterRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;

    public ServerSyncService(IDayCounterRepository repo, IUnitOfWork uow, IDateTimeProvider clock)
    {
        _repo = repo;
        _uow = uow;
        _clock = clock;
    }

    public async Task<SyncPullResponse> PushAsync(Guid userId, SyncPushRequest request, CancellationToken cancellationToken = default)
    {
        // Track which incoming item wants to be primary; newest LastModifiedUtc wins.
        SyncItemDto? primaryCandidate = null;

        foreach (var change in request.Changes)
        {
            var existing = await _repo.GetByIdAsync(change.Id, cancellationToken);
            if (existing is not null && existing.UserId != userId)
            {
                continue; // never touch another user's row
            }

            if (change.SyncStatus == SyncStatus.PendingDelete)
            {
                if (existing is not null)
                {
                    _repo.Remove(existing);
                }
                continue;
            }

            if (change.IsPrimary &&
                (primaryCandidate is null || change.LastModifiedUtc > primaryCandidate.LastModifiedUtc))
            {
                primaryCandidate = change;
            }

            if (existing is null)
            {
                var entity = new DayCounterItem { Id = change.Id, UserId = userId };
                change.ApplyTo(entity);
                entity.IsPrimary = false; // defer primary to reconciliation (avoids transient index conflicts)
                await _repo.AddAsync(entity, cancellationToken);
            }
            else if (change.LastModifiedUtc > existing.LastModifiedUtc)
            {
                // Last-write-wins: only overwrite when the incoming change is strictly newer.
                change.ApplyTo(existing);
                existing.UserId = userId;
                existing.IsPrimary = false; // deferred
                _repo.Update(existing);
            }
        }

        await _uow.SaveChangesAsync(cancellationToken);
        await ReconcilePrimaryAsync(userId, primaryCandidate?.Id, cancellationToken);

        return await PullAsync(userId, since: null, cancellationToken);
    }

    public async Task<SyncPullResponse> PullAsync(Guid userId, DateTime? since, CancellationToken cancellationToken = default)
    {
        var items = await _repo.GetByUserAsync(userId, cancellationToken);
        IEnumerable<DayCounterItem> selected = since is null
            ? items
            : items.Where(c => c.LastModifiedUtc > since.Value);

        var dtos = selected.Select(c => c.ToSyncDto()).ToList();
        return new SyncPullResponse(dtos, _clock.UtcNow.UtcDateTime);
    }

    private async Task ReconcilePrimaryAsync(Guid userId, Guid? desiredPrimaryId, CancellationToken cancellationToken)
    {
        var all = await _repo.GetByUserAsync(userId, cancellationToken);

        // The primary is the client-requested one, else any surviving existing primary.
        Guid? target = desiredPrimaryId ?? all.FirstOrDefault(c => c.IsPrimary)?.Id;
        if (target is null)
        {
            return; // nothing wants to be primary and none exists
        }

        var now = _clock.UtcNow.UtcDateTime;

        // Demote other primaries first (separate save → never two primaries at once for SQLite).
        var demoted = false;
        foreach (var c in all.Where(c => c.IsPrimary && c.Id != target))
        {
            c.IsPrimary = false;
            c.LastModifiedUtc = now;
            _repo.Update(c);
            demoted = true;
        }
        if (demoted)
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }

        var targetRow = all.FirstOrDefault(c => c.Id == target);
        if (targetRow is not null && !targetRow.IsPrimary)
        {
            targetRow.IsPrimary = true;
            targetRow.LastModifiedUtc = now;
            _repo.Update(targetRow);
            await _uow.SaveChangesAsync(cancellationToken);
        }
    }
}
