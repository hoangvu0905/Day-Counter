# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Annum is a day-counting + Vietnamese-lunar-calendar app built as one Clean Architecture .NET solution. A single pure domain core (`Annum.Core`) is reused unchanged across a Blazor WASM web client, a .NET MAUI Android app (with native home-screen widgets), and an ASP.NET Core Web API. See `README.md` for the feature list, full API endpoint table, and domain-concept walkthrough; this file covers what you need to build/change the code and the non-obvious wiring.

## Commands

Everything except the mobile app builds without the Android workload. Use the **solution filter** `Annum.NonMobile.slnf` — the full `Annum.sln` pulls in `Annum.Mobile` (net10.0-android) and needs the Android SDK.

```bash
dotnet build Annum.NonMobile.slnf
dotnet test  Annum.NonMobile.slnf          # 75 tests, all green

# Single test class / method:
dotnet test Annum.NonMobile.slnf --filter "FullyQualifiedName~DayCountingServiceTests"
# Use ~ (contains), NOT = (exact): exact-match won't hit [Theory] cases, whose
# display names carry an argument suffix. ~ works for both [Fact] and [Theory].

dotnet run --project src/Annum.API      # SQLite annum.db auto-created, migrations applied on startup; Swagger at /swagger (Dev only)
dotnet run --project src/Annum.Web      # Blazor WASM client
```

**Mobile** (requires MAUI workload + Android SDK API 36). This machine's default SDK lacks API 36; a pinned one lives at `C:\Users\NGUV\android-sdk-annum`:

```bash
dotnet build src/Annum.Mobile/Annum.Mobile.csproj -p:AndroidSdkDirectory=C:\Users\NGUV\android-sdk-annum
```

**Migrations** (`dotnet-ef` is a local tool — `dotnet tool restore` first):

```bash
dotnet ef migrations add <Name> --project src/Annum.Infrastructure --startup-project src/Annum.API
```

**Port alignment for local dev:** out of the box the three ends disagree. Web expects the API at `https://localhost:7233/` (`src/Annum.Web/wwwroot/appsettings.json` → `ApiBaseUrl`), Mobile expects `https://10.0.2.2:7233/` (emulator loopback, hardcoded in `MauiProgram.cs`), but the API's `launchSettings.json` serves `7182`/`5098` and its CORS allows `7777`/`5555`. Simplest fix: `dotnet run --project src/Annum.API --urls "https://localhost:7233;http://localhost:5098"` and add the Web origin to `Cors:AllowedOrigins` in `src/Annum.API/appsettings.json`.

## Framework split (this trips people up)

`global.json` pins the **SDK to 10.0.204**, but only `Annum.Mobile` targets **net10.0-android**. `Annum.Core`, `Annum.Infrastructure`, `Annum.API`, `Annum.Web`, and `Annum.Tests` all target **net8.0** (EF Core 8) — the .NET 10 SDK builds them via roll-forward. Don't assume a single TFM across the solution; keep package/TFM expectations per-project. A machine with SDK 10 but no .NET 8 targeting packs will fail to build.

## Architecture — the seams that matter

Dependencies point **inward**; `Annum.Core` is BCL-only (zero PackageReferences) and deterministic. That purity is what lets the same counting/calendar code run in the browser, on Android, and in widget processes.

**Two kinds of interfaces live in `Annum.Core`:**
- *Implemented inside Core:* `IDayCountingService`→`DayCountingService`, `ICalendarService`→`CalendarService`, `ILunarCalendarConverter`→`LunarCalendarConverter`, `IHolidayProvider`→`VietnameseHolidayProvider`.
- *Pure seams implemented by outer layers:* `IDateTimeProvider`, all repositories, `IUnitOfWork`, `IAuthService`/`ITokenService`/`IPasswordHasher`, `ISyncService` (client) and `IServerSyncService` (server).

**DI composition is layered and opt-in** (all in `Annum.Infrastructure`):
- `AddAnnumCore()` — pure domain services + clock, all **singletons**, no DB.
- `AddAnnumInfrastructure(Action<DbContextOptionsBuilder>)` — calls `AddAnnumCore` internally, then adds `AnnumDbContext` + repositories + `IUnitOfWork` + `IServerSyncService` as **scoped**. **The caller supplies the DB provider** — `Program.cs` does `AddAnnumInfrastructure(o => o.UseSqlite(cs))`. This is the *only* place SQLite is chosen at runtime.
- `AddAnnumAuth(IConfiguration)` — **separate** from infrastructure (not folded in); binds `Jwt`/`Auth` config and registers the auth stack.

Each host wires these differently: **API** uses all three; **Web** references *only* `Annum.Core` (no EF) and registers Core services + web-specific `WebDateTimeProvider`/`WebSyncService`/`LocalCounterStore`; **Mobile** uses `AddAnnumInfrastructure` for on-device SQLite. New `IEntityTypeConfiguration` classes are auto-discovered via `ApplyConfigurationsFromAssembly` — no manual registration.

**The two domain engines** (`Annum.Core/Services/`):
- `DayCountingService` decides the *number* shown (`GetIndexForDate`/`GetCountForToday`/`GetBreakdown`).
- `CalendarService` is the month-grid + **encounter/overlay** engine — it decides *which* cells get a counter overlay, then delegates the number to `DayCountingService`. `PrepareCounters` derives each stop-on-encounter counter's `EndBoundary` as the next distinct target date (half-open `[Target, nextTarget)`); this is the only place counters interact. `CalendarService` composes `ILunarCalendarConverter` + `IHolidayProvider` + `IDayCountingService` + `IDateTimeProvider`.

**Sync model** (contracts in `Annum.Core/Contracts/`, shared by API + Mobile): upsert-by-GUID, last-write-wins on `LastModifiedUtc`. **Client GUID == server GUID — no id remapping.** `SyncMapping.ApplyTo` deliberately skips `UserId` and forces `SyncStatus=Synced`; ownership + primary reconciliation are the *server's* job (`ServerSyncService`). Note both `WebSyncService` and `MobileSyncService` are **destructive on the client** — after pushing, they replace the entire local set with the server snapshot. A local row that didn't push is lost; don't treat client sync as a merge.

## Conventions

- **Determinism:** no `DateTime.Now`/`UtcNow`/`Today` anywhere except `IDateTimeProvider` implementations. Services read `_clock.Today`. Tests inject a frozen `FakeDateTimeProvider`. Preserve this when adding date logic.
- **Types:** domain services and all concrete classes are `sealed`; value/DTO types are `sealed record`; entities (`DayCounterItem`, `User`, `AppSettings`) are plain mutable classes. File-scoped namespaces, Nullable + ImplicitUsings on.
- **Persistence:** repositories only *stage* changes (`AddAsync`/`Update`/`Remove`); the **only** commit point is `IUnitOfWork.SaveChangesAsync`. `null` `UserId` means anonymous (offline) data. Enums persist as int via `HasConversion<int>()`.
- **No libraries for mapping/validation:** entity↔DTO mapping is hand-written extension methods (`ToDto`/`ToSyncDto`/`ApplyTo`); validation is manual (private `Validate` methods + `ColorHex.IsValid`/`Normalize`). No AutoMapper, no FluentValidation, no Moq (tests wire real collaborators + two hand-written fakes).
- **API controllers** scope every query to `User.GetUserId()` (the `sub` claim, via `ClaimsPrincipalExtensions`) — never trust a `UserId` from the request body. Ownership is enforced by fetch-then-compare returning `NotFound` (not `Forbid`) for foreign ids.
- **Mobile MVVM:** despite referencing CommunityToolkit.Mvvm, VMs do **not** use the `[ObservableProperty]`/`[RelayCommand]` source generators — they use hand-written `SetProperty(ref …)` and commands built in the ctor. Match this style. Singletons that need EF (`CounterDataService`, `MobileSyncService`) take `IServiceScopeFactory` and open a scope per call — never inject a scoped repo/DbContext into them.
- **Tests:** class `<Subject>Tests` in `namespace Annum.Tests.<Folder>`; methods `Pascal_Words_With_Underscores`; FluentAssertions everywhere. Each test news up its own `SqliteInMemoryDatabase` or `ApiFactory` for isolation (xUnit parallelizes across classes). The `:memory:` schema only survives because one connection is held open for the fixture's lifetime — always go through `db.CreateContext()`.

## Critical gotchas

- **Single-primary invariant needs a two-phase save.** A filtered unique index (`UX_DayCounters_Primary`, `HasFilter("IsPrimary = 1")`, SQLite-specific) enforces one primary per user. SQLite validates it per-statement, so demoting the old primary and promoting the new one **cannot happen in one `SaveChanges`** — code demotes in a separate save *before* saving the new primary (`CountersController`, `CounterDataService.SaveAsync`, `ServerSyncService.ReconcilePrimaryAsync`). Preserve this split; it is intentionally non-atomic. Also: the first counter for a user is auto-promoted to primary regardless of the requested flag. The index does **not** constrain anonymous (`UserId NULL`) rows — SQLite treats NULLs as distinct — so single-primary for anonymous data is app-layer-only.
- **"Provider-agnostic" is only true at DI-registration time.** The scaffolded migration uses SQLite column types and the Infrastructure csproj hard-references `Microsoft.EntityFrameworkCore.Sqlite` (the design-time factory needs it). Switching providers means regenerating migrations, not just changing the one DI line.
- **Date basis is inconsistent across hosts.** Server `DateTimeProvider.Today` is UTC; `WebDateTimeProvider.Today` and some Mobile/widget code use device-local `DateTime.Today`. Near midnight / far from UTC the headline count and the calendar/widget "today" can differ by a day.
- **Android widgets run outside the app process and DI.** They read a JSON snapshot at `FilesDir/annum_widget.json` (`WidgetSnapshotStore`) written by app code after every mutation, and construct `new DayCountingService(new DateTimeProvider())` directly. Widgets only refresh when app code calls `Save` + `WidgetUpdater.UpdateAll()`, or via `DateChangeReceiver` at date change/boot (`updatePeriodMillis=0`, so the OS never auto-refreshes). Widget provider/activity `Name` attributes must match the `widget_*_info.xml` `android:configure` values (`vn.elca.annum.*`, the csproj `ApplicationId`).
- **`FluentAssertions` is pinned to 6.12.0** (last MIT-licensed line) — do not upgrade to 7.x/8.x.
- **`TreatWarningsAsErrors=false`** (`Directory.Build.props`) — a green build can hide nullable/analyzer warnings; the test run is the real gate.
- **Committed `Jwt:Key` in `appsettings.json` is a dev placeholder.** Supply real secrets via user-secrets/env in any shared env. `Web/wwwroot/appsettings.json` is served publicly — never put secrets there. API CORS fails *open* (allow-any) if `Cors:AllowedOrigins` is empty.

## Documentation

`docs/IMPLEMENTATION_PLAN.md` (architecture + 13-part backlog, the source of truth), `docs/STATUS.md` (per-story status board), `docs/stories/P00–P12` (one self-contained story per part). XML doc comments in Core/Infrastructure reference these "Part N" numbers as the feature map. The project uses a lightweight BMAD loop — see `docs/`.
