# Annum — Implementation Status

Legend: ⬜ Todo · 🟦 InProgress · 🟨 Review · ✅ Done · — n/a

| Story | Part | Title                              | Status | Tests | Notes |
|-------|------|------------------------------------|:------:|:-----:|-------|
| P00   | 0    | Solution & project scaffolding     |   ✅   |  —    | 5 projects; repo SDK now 10.0.204 (shared libs stay net8.0) |
| P01   | 1    | Core: entities/enums/interfaces    |   ✅   |  ✅   | 18 tests |
| P02   | 2    | Core: lunar calendar + holidays    |   ✅   |  ✅   | Tết/Mid-Autumn/Hùng-Kings, round-trip |
| P03   | 3    | Core: counting + breakdown         |   ✅   |  ✅   | IncludeCurrentDay/countdown/breakdown edges |
| P04   | 4    | Core: calendar + encounter overlay |   ✅   |  ✅   | Handoff/overlap/countdown/hidden/chain/primary |
| P05   | 5    | Infra: EF Core + repositories      |   ✅   |  ✅   | SQLite, migration, single-primary index |
| P06   | 6    | Auth: Local/Google/Facebook + JWT  |   ✅   |  ✅   | PBKDF2, JWT, IExternalTokenVerifier |
| P07   | 7    | API: controllers + DI + Swagger    |   ✅   |  ✅   | Auth/Counters/Settings; integration tests |
| P08   | 8    | Offline → server sync              |   ✅   |  ✅   | Contracts + server merge; /api/sync |
| P09   | 9    | Web: Blazor WASM (4 tabs)          |   ✅   |  —    | 4 tabs + offline + client sync; builds 0/0 |
| P10   | 10   | Mobile: MAUI Android (4 tabs)      |   ✅   |  —    | net10.0-android; EF SQLite local; sync/auth. Toolchain build verified once; user builds/tests |
| P11   | 11   | Mobile: native widgets             |   ✅   |  —    | 1x1 / 2x1 / large A·B·C + config activity + date-change receiver |
| P12   | 12   | Tests: xUnit + FluentAssertions    |   ✅   |  ✅   | **75 tests**; isolated SQLite :memory:; calendar structure added |

**Backend + Web: 75 automated tests, all green.**
Mobile (P10/P11) compiles against the Android toolchain (verified once); not covered by automated tests — build/run on device/emulator.

## Android build note
- Repo SDK pinned to **10.0.204** (`global.json`); shared libraries remain **net8.0**, `Annum.Mobile` is **net10.0-android** (API 36 compile).
- This machine's default Android SDK (`C:\Program Files (x86)\Android\android-sdk`) lacks API 36 and isn't writable without admin. API 36 + build-tools 36 were installed to **`C:\Users\NGUV\android-sdk-annum`**.
- Build/run Mobile with:
  `dotnet build src/Annum.Mobile/Annum.Mobile.csproj -p:AndroidSdkDirectory=C:\Users\NGUV\android-sdk-annum`
  (or install API 36 into the default SDK via Android Studio / elevated `InstallAndroidDependencies`).
- Set the API base URL in `MauiProgram.cs` (default `https://10.0.2.2:7233/` = emulator → host).

_Last updated: 2026-07-02 (P00–P12 complete; 75 tests passing; Mobile code complete, user to build on Android)_
