# Story P05 — Infrastructure: EF Core, DbContext, Repositories, Migrations

- **Status:** Done
- **Part / Epic:** 5
- **Depends on:** P01
- **Owner:** dev agent

## Goal
SQLite persistence behind Core's repository interfaces, provider-swappable via DI.

## Context / Dev Notes
- `AddAnnumInfrastructure(services, Action<DbContextOptionsBuilder>)` takes the provider from the caller — **no hardcoded UseSqlite** (swap is one line at the composition root).
- `AddAnnumCore()` registers the pure Core services + real clock (usable by DB-less clients like WASM).
- Single-primary enforced by a filtered unique index `WHERE IsPrimary = 1` (SQLite-compatible SQL; NULL UserId rows are distinct in SQLite, so anonymous single-primary is a service-layer rule — documented in the configuration).

## Tasks / Subtasks
- [x] `Persistence/AnnumDbContext.cs` + entity configurations (keys, ColorHex len, UserId index, filtered unique primary index, unique email, unique settings-per-user).
- [x] Repositories (`DayCounter`, `User`, `AppSettings`) + `EfUnitOfWork` + `Time/DateTimeProvider`.
- [x] `DependencyInjection.cs` (`AddAnnumCore`, `AddAnnumInfrastructure`).
- [x] `Persistence/AnnumDbContextFactory.cs` (design-time) + `InitialCreate` migration.
- [x] EF Core 8.0.10 packages; local `dotnet-ef` 8.0.10 tool manifest.

## Acceptance Criteria
- [x] Migration `InitialCreate` generated (filtered index present).
- [x] Repository CRUD round-trips across contexts (via `EfUnitOfWork`).
- [x] User-scoped queries filter by owner; `GetPrimaryAsync` works.
- [x] Two primaries for same user → `DbUpdateException`.

## Tests (QA gate)
- `Infrastructure/DayCounterRepositoryTests.cs` (4 tests) + `Fakes/SqliteInMemoryDatabase.cs` (isolated `:memory:`, connection kept open). All green.

## Implementation Prompt (paste to API)
> See Part 5 in IMPLEMENTATION_PLAN.md.

## Change Log / Decisions
- 2026-07-02 — No FK between `DayCounterItem.UserId` and `User` (anonymous counters have null UserId; keeps counter tests independent of user rows). Revisit if referential integrity is needed server-side.
- 2026-07-02 — Migration output dir `Persistence/Migrations`. Design-time factory uses SQLite; runtime provider still caller-chosen.
- 2026-07-02 — Registered Core domain services from Infrastructure (Core stays DI-free per the plan).
