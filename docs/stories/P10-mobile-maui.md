# Story P10 — Mobile: .NET MAUI (Android) — 4 tabs + local SQLite + sync

- **Status:** Done (code complete; Android build/run to be done by the user)
- **Part / Epic:** 10
- **Depends on:** P01–P05, P07, P08
- **Owner:** dev agent

## Goal
The Android app, reusing Core logic and the Infrastructure EF/SQLite stack locally, with the same 4 tabs and login-triggered sync.

## Context / Dev Notes
- **TFM decision:** this machine only has the **.NET 10** MAUI/Android workloads, so `Annum.Mobile` is **net10.0-android** (compile API 36) while Core/Infrastructure stay **net8.0** (a newer app TFM can consume them). Repo `global.json` bumped to SDK **10.0.204**; the 75 net8 tests still pass under it.
- **Local-first:** `AddAnnumInfrastructure(UseSqlite(<AppData>/annum.db3))` reuses `AnnumDbContext` + repositories on-device; `Database.Migrate()` at startup.
- CommunityToolkit.Mvvm; ViewModels use `ObservableObject` + explicit `AsyncRelayCommand` (no source generators). Services resolve a DI **scope per operation** (`IServiceScopeFactory`) to avoid a captive/long-lived DbContext.
- `MobileAuthService` (Preferences-persisted JWT; sync on sign-in), `MobileSyncService : ISyncService` (push pending → replace local with server snapshot), `ICounterDataService`/`CounterDataService` (CRUD + first-auto-primary + single-primary two-phase save + writes the widget snapshot).
- 5 Shell tabs: Total Days, Breakdown, Counters (CRUD), Calendar (grid + overlays), Account (login).

## Tasks / Subtasks
- [x] Regenerated project from the MAUI template; trimmed to net10.0-android; added Core/Infra refs + CommunityToolkit.Mvvm.
- [x] `MauiProgram` DI + startup migration; `AppShell` 5 tabs; removed template MainPage.
- [x] Services (auth, sync, data) + web-local auth DTOs.
- [x] ViewModels (Total, Breakdown, Counters, Calendar, Login) + `HexToColor`/`InvertBool` converters.
- [x] Views (XAML + code-behind) for all 5 pages.

## Acceptance Criteria
- [x] Toolchain builds (verified once against API 36 → 0 errors).
- [ ] *(User)* Runs on emulator/device: anonymous CRUD persists locally; login syncs to API.

## Tests (QA gate)
- No automated MAUI UI tests (out of scope). Core logic it relies on is covered by the 75 backend tests.

## Change Log / Decisions
- 2026-07-02 — Retargeted Mobile to net10.0-android (+ repo SDK 10.0.204) because .NET 8 MAUI workloads aren't installed. Installed API 36 to `C:\Users\NGUV\android-sdk-annum` (default SDK path needs admin); build with `-p:AndroidSdkDirectory=...`. See STATUS "Android build note".
- 2026-07-02 — Per user instruction, did not run repeated Android builds; the single toolchain probe confirmed the environment. User will build/test on Android.
- 2026-07-02 — DEBUG HttpClient accepts the ASP.NET dev cert (emulator → `https://10.0.2.2:7233/`).
