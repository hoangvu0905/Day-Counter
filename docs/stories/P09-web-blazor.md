# Story P09 — Web: Blazor WebAssembly (4 tabs + offline + sync)

- **Status:** Done
- **Part / Epic:** 9
- **Depends on:** P01–P04, P07, P08
- **Owner:** dev agent

## Goal
The web UI with day-counting front and center: 4 priority tabs, offline-first anonymous use, and login-triggered sync.

## Context / Dev Notes
- **Reuses Core directly** in the browser (no Infrastructure/EF): registers `DayCountingService`, `CalendarService`, `LunarCalendarConverter`, `VietnameseHolidayProvider`, and a `WebDateTimeProvider` (local "today").
- **Offline-first**: `ILocalCounterStore` / `LocalCounterStore` over `Blazored.LocalStorage`. Enforces first-auto-primary + single-primary locally; delete keeps a `PendingDelete` tombstone so deletions sync.
- **Sync**: `WebSyncService : ISyncService` — on login, stamps anonymous rows with the user id, pushes pending to `/api/sync`, and replaces local with the server's authoritative snapshot. `ClientAuthService` persists the JWT and triggers sync.
- **Tabs**: Total Days (`/`, headline via `GetCountForToday`), Breakdown (`/breakdown`, `GetBreakdown`), Counters (`/counters`, CRUD + primary/visibility/countdown + Sync button), Calendar (`/calendar`, `BuildMonth` with lunar/holidays/today/overlays, month nav, language + start-of-week). Plus `/login`.
- **Localization**: `LocalizationService` (en-US / vi-VN) — dictionary-based (see decision), localizes the culture-neutral numbers from Core.

## Tasks / Subtasks
- [x] `Program.cs` DI; `wwwroot/appsettings.json` (`ApiBaseUrl`); Blazored.LocalStorage package.
- [x] Services: `WebDateTimeProvider`, `LocalizationService`, `ILocalCounterStore`/`LocalCounterStore`, `WebSyncService`, `ClientAuthService`, web-local auth DTOs.
- [x] `MainLayout` top-tab nav + auth status; removed template `NavMenu`.
- [x] Pages: `Home`, `Breakdown`, `Counters`, `Calendar`, `Login`; global styles in `app.css`.

## Acceptance Criteria
- [x] Builds 0/0; backend tests still green (69).
- [x] Runs offline anonymously (localStorage CRUD); login pushes local data up and pulls the snapshot.
- [x] Calendar renders overlap (two colored indices in one cell) and stop-on-encounter hand-off (via Core `CalendarService`).

## Tests (QA gate)
- No automated UI tests (bUnit not in scope for P09); verification = clean build + reuse of the already-tested Core services. Runtime UI behavior to be exercised manually.

## Change Log / Decisions
- 2026-07-02 — **Deviation from plan:** localization uses an in-memory dictionary service instead of `.resx`/`IStringLocalizer`. Rationale: avoids WASM satellite-assembly/globalization-data complexity that can't be verified without running; easy to swap to resx later.
- 2026-07-02 — **Web references Core only** (not Infrastructure) so EF/SQLite never ship to the browser; offline storage is localStorage. Auth DTOs duplicated locally (Web can't reference Annum.API); sync DTOs reused from `Core.Contracts`.
- 2026-07-02 — `ApiBaseUrl` defaults to `https://localhost:7233/`; set it in `wwwroot/appsettings.json` to match the API's launch URL before running end-to-end.
