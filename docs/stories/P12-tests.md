# Story P12 — Tests: xUnit + FluentAssertions (isolated DB)

- **Status:** Done (grew alongside every story; final polish here)
- **Part / Epic:** 12
- **Depends on:** all prior parts
- **Owner:** dev agent

## Goal
Comprehensive, deterministic coverage — especially the encounter logic — with an isolated DB.

## Context / Dev Notes
- `FakeDateTimeProvider` (settable Today) for all date-dependent tests.
- `SqliteInMemoryDatabase` — kept-open `:memory:` connection, one per test; never touches the dev DB.
- API integration via `WebApplicationFactory<Program>` + isolated `:memory:` + stub external verifier.
- FluentAssertions pinned to **6.12.0** (free/Apache line; 8.x is commercial).

## Coverage (75 tests)
- Counting: IncludeCurrentDay 1/0, forward increments, countdown −1, Passed/Remaining/Today text.
- Breakdown: 1y4m15d, leap-Feb borrow, leap-day anniversary, same-date "0 days".
- Lunar: Tết 2024/2025, Mid-Autumn/Hùng-Kings, full-year round-trip, leap-month detection, culture switch.
- **Encounter matrix:** stop-on-encounter handoff, non-stopping overlap (two colors), countdown, hidden exclusion, T1→T2→T3 chain, primary-first ordering.
- **Calendar structure (added in P12):** start-of-week alignment (Mon/Sun), 6×7 grid, today flag, VN National-Day highlighting, hidden-counter-excluded-but-still-counts.
- Repositories: CRUD round-trip (via UoW), user filtering, primary lookup, single-primary index rejects a 2nd.
- Auth: hash round-trip/wrong/salted, JWT validates (sub+email), register→login, duplicate-email, external upsert-once.
- API: 401 for anonymous, first-auto-primary, single-primary toggle.
- Sync: create+adopt-user, last-write-wins, single-primary newest-wins, PendingDelete, pull-since, push→pull endpoint.

## Acceptance Criteria
- [x] `dotnet test` green (**75 passed / 0 failed**).
- [x] Encounter suite asserts exact indices, colors, and cell membership.
- [x] No test touches the dev/prod DB (isolated `:memory:`).

## Change Log / Decisions
- 2026-07-02 — Added `CalendarServiceStructureTests` to close the remaining matrix gaps (grid/start-of-week/today/holiday/hidden). Mobile (P10/P11) has no automated tests by design (Android UI); its counting math is Core-covered.
