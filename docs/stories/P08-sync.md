# Story P08 — Offline → Server Synchronization

- **Status:** Done
- **Part / Epic:** 8
- **Depends on:** P05, P07
- **Owner:** dev agent

## Goal
Anonymous local data flows up to the server on login; server changes flow down. Define the shared contracts and the authoritative server-side merge; client-side impl lands in P09/P10.

## Context / Dev Notes
- **Contracts** (`Annum.Core.Contracts`): `SyncItemDto` (counter fields + LastModifiedUtc + SyncStatus; **no UserId** — server scopes to sub), `SyncPushRequest`, `SyncPullResponse`, `SyncMapping` (ToSyncDto/ApplyTo).
- **Server merge** (`IServerSyncService`/`ServerSyncService` in Infrastructure):
  - Upsert **by Guid** (client Guid = server Guid, no remapping).
  - **PendingDelete** removes the row.
  - **Last-write-wins**: overwrite only when incoming `LastModifiedUtc` is strictly newer.
  - **Single-primary**: primary is *deferred to false* during the batch save, then reconciled (newest claimant wins) in a two-phase save — avoids SQLite's immediate filtered-unique-index violation.
  - `PushAsync` returns the authoritative snapshot; `PullAsync(since)` filters by LastModifiedUtc.
- **API**: `SyncController` [Authorize] — `POST /api/sync`, `GET /api/sync?since=`.
- `ISyncService` (client-side, Core) doc refined to enumerate the merge steps; concrete impl is P09/P10.

## Tasks / Subtasks
- [x] `Contracts/SyncContracts.cs`, `Contracts/SyncMapping.cs`.
- [x] `Interfaces/IServerSyncService.cs`; refined `ISyncService` doc.
- [x] `Infrastructure/Sync/ServerSyncService.cs`; registered in `AddAnnumInfrastructure`.
- [x] `API/Controllers/SyncController.cs`.

## Acceptance Criteria
- [x] Anonymous rows adopt UserId on push and persist.
- [x] Conflicting edits resolve by newest LastModifiedUtc.
- [x] Single-primary invariant holds after merge (newest wins).
- [x] PendingDelete removes rows; pull-since filters correctly.

## Tests (QA gate)
- `Sync/ServerSyncServiceTests.cs` (5): create+adopt, LWW, single-primary newest-wins, PendingDelete, pull-since.
- `Api/SyncApiTests.cs` (2): push→pull round-trip through the endpoint, anonymous → 401.

## Change Log / Decisions
- 2026-07-02 — **Refinement vs plan:** server merge logic extracted into `IServerSyncService` (Infrastructure) instead of living in the controller, so it's unit-testable without HTTP. Controller stays thin.
- 2026-07-02 — Primary handling deferred-then-reconciled (two-phase save) to respect the SQLite filtered unique index — same pattern as P07's toggle.
- 2026-07-02 — `PushAsync` returns the full authoritative snapshot (convenient one-round-trip reconcile for clients). Pull-since does not convey hard deletes (no tombstones) — deletes propagate via push; documented limitation.
