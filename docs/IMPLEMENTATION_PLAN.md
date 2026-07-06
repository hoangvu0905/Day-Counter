# Annum — Lunar & Day Counter · Implementation Plan

> **Vietnamese name:** *Lịch Đếm Ngày — Annum*
> **Stack:** .NET 8 · Clean Architecture · EF Core (SQLite) · ASP.NET Core Web API · Blazor WebAssembly · .NET MAUI (Android + Native Widgets) · xUnit + FluentAssertions
> **Focal feature:** Personalized **day counting**, with a supporting Solar/Lunar calendar view.

This document is split into **implementation Parts (0–12)**. Each Part is self-contained: it lists its dependencies, deliverables, the exact algorithms/contracts to implement, acceptance criteria, and a **ready-to-paste API prompt**. Implement them **in order** — later Parts assume the types created earlier.

> **Working method:** we execute this backlog using a **lightweight BMAD** loop (see next section) — each Part becomes a self-contained story, implemented one at a time behind a QA gate.

---

## Methodology — Lightweight BMAD (context-engineered agile)

We build Annum using a **lightweight adaptation of BMAD** (*Breakthrough Method of Agile AI-Driven Development*). We keep BMAD's one high-value practice — **self-contained, context-engineered stories implemented one at a time behind a QA gate** — and deliberately drop the heavyweight ceremony (formal PRD, framework install, distinct multi-persona hand-offs) that a solo greenfield project doesn't need.

### Roles, collapsed
| BMAD role | Here |
|---|---|
| Analyst / PM | *This document* is the PRD + backlog. |
| Architect | §0 Architecture Overview + Appendix B invariants. |
| Scrum Master | You (or an AI) expand each **Part → a story file** before coding it. |
| Dev | Implement exactly one story per session via its API prompt. |
| QA | Verify against the story's Acceptance Criteria + the Part 12 tests. |

### Artifacts (source of truth → working docs)
- **`docs/IMPLEMENTATION_PLAN.md`** — architecture + the 13-item backlog (this file). Edit *here first* whenever scope changes.
- **`docs/stories/P##-*.md`** — one **self-contained** story per Part, expanded so a fresh AI session needs *no other file* to implement it. Story ID = `P<partNumber>` (Part 0 → `P00`, … Part 12 → `P12`).
- **`docs/STATUS.md`** — the running board: one row per story with status + test state.

### The per-story loop
1. **Draft** — expand the Part into `docs/stories/P##-*.md` using the template (Appendix D). Pull the relevant invariants (Appendix B) *into* the story's Dev Notes so it stands alone.
2. **Implement** — paste the story's *Implementation Prompt* to the API. One story per session keeps context small and focused.
3. **Verify (QA gate)** — check every Acceptance Criterion; write/run the matching Part 12 tests; they must be green.
4. **Record** — set the story to `Done`, update `STATUS.md`, and log any decisions in the story's Change Log.

### Story states
`Draft → Approved → InProgress → Review → Done`

### Global Definition of Done (applies to every story)
- Builds clean (`dotnet build`); Nullable warnings addressed.
- All Acceptance Criteria in the story are met.
- Matching Part 12 tests written **and** passing (`dotnet test`).
- Appendix B invariants preserved.
- `STATUS.md` updated; decisions captured in the story's Change Log.

> **Scope discipline:** if implementation reveals a needed change, update this plan (and the story) *first*, then code — so the plan never drifts from reality.

---

## 0. Architecture Overview

### 0.1 Guiding principles
- **Dependency rule:** dependencies point *inward*. `Annum.Core` depends on nothing. UI/Infra depend on Core, never the reverse.
- **Business logic lives in `Annum.Core`** as pure, deterministic services (no `DateTime.Now`, no DB, no HTTP). This is what makes the counting/calendar logic reusable across Web, Mobile, and Widgets and trivially unit-testable.
- **Swappable persistence:** all data access goes through repository *interfaces* defined in Core. Switching SQLite → SQL Server/PostgreSQL is a one-line DI change.
- **Swappable "now":** every service that needs the current date takes an `IDateTimeProvider`. Tests inject a frozen clock.

### 0.2 Project dependency graph

```
                         ┌────────────────┐
                         │   Annum.Core   │  (Entities, Enums, Interfaces,
                         │  (no deps)     │   Domain Services, Value Objects,
                         └───────┬────────┘   Shared DTOs/Contracts)
                                 │
         ┌───────────────┬───────┴───────┬────────────────────┐
         │               │               │                    │
┌────────▼───────┐ ┌─────▼─────────┐ ┌───▼──────────┐ ┌───────▼────────┐
│ Annum.Infra    │ │  Annum.Web    │ │ Annum.Mobile │ │  Annum.Tests   │
│ (EF Core,      │ │ (Blazor WASM, │ │ (MAUI, local │ │ (xUnit,        │
│  repos, auth,  │ │  HTTP client, │ │  SQLite via  │ │  FluentAssert, │
│  lunar impl)   │ │  IndexedDB)   │ │  Infra, TCP  │ │  isolated DB)  │
└────────┬───────┘ └───────────────┘ │  sync,       │ └────────────────┘
         │                           │  widgets)    │
┌────────▼───────┐                   └──────┬───────┘
│  Annum.API     │◄──────────────────────── (HTTP sync)
│ (Web API,      │
│  JWT, OAuth,   │
│  sync endpts)  │
└────────────────┘
```

- `Annum.Infrastructure → Annum.Core`
- `Annum.API → Annum.Core, Annum.Infrastructure`
- `Annum.Web → Annum.Core` (talks to API over HTTP; offline store = browser)
- `Annum.Mobile → Annum.Core, Annum.Infrastructure` (reuses EF Core SQLite locally; syncs to API over HTTP)
- `Annum.Tests → Annum.Core, Annum.Infrastructure` (+ API for integration tests)

### 0.3 NuGet package map (target versions: .NET 8 / EF Core 8)

| Project | Packages |
|---|---|
| `Annum.Core` | *(none — keep it dependency-free; only BCL)* |
| `Annum.Infrastructure` | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.IdentityModel.Tokens`, `System.IdentityModel.Tokens.Jwt`, `Google.Apis.Auth` (Google id_token verification) |
| `Annum.API` | `Microsoft.AspNetCore.Authentication.JwtBearer`, `Swashbuckle.AspNetCore`, `Microsoft.EntityFrameworkCore.Design` |
| `Annum.Web` | `Microsoft.AspNetCore.Components.WebAssembly`, `Microsoft.AspNetCore.Components.WebAssembly.DevServer`, `Blazored.LocalStorage`, `Microsoft.Extensions.Http` |
| `Annum.Mobile` | MAUI workload; `Microsoft.EntityFrameworkCore.Sqlite`; `CommunityToolkit.Mvvm` |
| `Annum.Tests` | `xunit`, `xunit.runner.visualstudio`, `FluentAssertions`, `Microsoft.EntityFrameworkCore.Sqlite` (in-memory `:memory:`), `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.Mvc.Testing` (for API integration) |

### 0.4 Cross-cutting conventions
- **All code comments in English.** Nullable reference types **enabled** everywhere. `LangVersion` = latest.
- **Dates:** persist `DateTime` as **UTC**; counting/calendar logic operates on **`DateOnly`** (date-only) to avoid time-of-day bugs. `TargetDate` is conceptually a calendar date.
- **IDs:** `Guid` primary keys, **client-generated**, so the same Id survives offline→server sync with no remapping.
- **Money/format-free numbers**; colors are `#RRGGBB` hex strings validated in Core.
- **No secrets in source.** OAuth client IDs/secrets and JWT signing key come from configuration/user-secrets/env.

### 0.5 Build order at a glance

| Part | Project | Theme |
|---|---|---|
| 0 | Solution | Scaffold solution, projects, references, packages |
| 1 | Core | Entities, Enums, Value Objects, Interfaces |
| 2 | Core | Vietnamese Lunar calendar converter + holidays |
| 3 | Core | Day-counting + date-breakdown services |
| 4 | Core | Calendar engine + **encounter/overlay** logic |
| 5 | Infrastructure | EF Core `DbContext`, repositories, migrations |
| 6 | Infrastructure + API | Auth (Local/Google/Facebook) + JWT |
| 7 | API | Controllers, DTOs, DI wiring, Swagger |
| 8 | Core + API | **Offline → server sync** contracts & endpoint |
| 9 | Web | Blazor WASM: 4 tabs + offline (IndexedDB) + sync |
| 10 | Mobile | MAUI: 4 tabs + local SQLite + sync |
| 11 | Mobile | **Android native widgets** (1x1, 2x1, large A/B/C) |
| 12 | Tests | xUnit + FluentAssertions, isolated DB, encounter tests |

---

## Part 0 — Solution & Project Scaffolding

**Depends on:** nothing.
**Goal:** create the `Annum` solution with all six projects, references, and package baselines so every later Part has a home.

**Deliverables**
- `Annum.sln`
- `src/Annum.Core/Annum.Core.csproj` (`net8.0`, classlib, Nullable enabled)
- `src/Annum.Infrastructure/Annum.Infrastructure.csproj` (`net8.0`, classlib)
- `src/Annum.API/Annum.API.csproj` (`net8.0`, `Microsoft.NET.Sdk.Web`)
- `src/Annum.Web/Annum.Web.csproj` (Blazor WASM)
- `src/Annum.Mobile/Annum.Mobile.csproj` (`net8.0-android`, MAUI)
- `tests/Annum.Tests/Annum.Tests.csproj` (xUnit)
- Solution-wide `Directory.Build.props` (Nullable, ImplicitUsings, LangVersion, TreatWarningsAsErrors optional)
- `.editorconfig`, `.gitignore` (VS/.NET)

**Reference wiring**
```
Infrastructure → Core
API            → Core, Infrastructure
Web            → Core
Mobile         → Core, Infrastructure
Tests          → Core, Infrastructure   (Mvc.Testing for API later)
```

**Acceptance criteria**
- `dotnet build Annum.sln` succeeds with empty/placeholder projects.
- `dotnet test` runs (0 tests) without error.

**API prompt**
> Scaffold a .NET 8 solution named `Annum` using Clean Architecture. Create these projects with the folder layout `src/` and `tests/`: `Annum.Core` (classlib), `Annum.Infrastructure` (classlib), `Annum.API` (Microsoft.NET.Sdk.Web), `Annum.Web` (Blazor WebAssembly), `Annum.Mobile` (.NET MAUI, `net8.0-android`), `Annum.Tests` (xUnit). Wire project references per this graph: Infrastructure→Core; API→Core,Infrastructure; Web→Core; Mobile→Core,Infrastructure; Tests→Core,Infrastructure. Add a `Directory.Build.props` enabling Nullable, ImplicitUsings, and LangVersion=latest for all projects. Add a standard .NET `.gitignore`. Provide the exact `dotnet` CLI commands and the final `.csproj` contents. Do not add domain code yet.

---

## Part 1 — Core: Entities, Enums, Value Objects, Interfaces

**Depends on:** Part 0.
**Goal:** the domain vocabulary the whole system speaks.

### 1.1 Enums (`Annum.Core.Enums`)
```csharp
public enum AuthProvider { Local = 0, Google = 1, Facebook = 2 }
public enum SyncStatus { Synced = 0, PendingCreate = 1, PendingUpdate = 2, PendingDelete = 3 }
public enum CountDirection { Passed, Remaining, Today }
```
> `StartOfWeek` uses the BCL `System.DayOfWeek`. `Language` is stored as a culture string (`"en-US"`, `"vi-VN"`).

### 1.2 Entities (`Annum.Core.Entities`)
- **`User`**: `Id (Guid)`, `Email (string)`, `PasswordHash (string?)` (null for external-only), `AuthProvider`, `CreatedAt (DateTime UTC)`, optional `ExternalId (string?)`, `DisplayName (string?)`.
- **`DayCounterItem`**:
  - `Id (Guid)`, `UserId (Guid?)` — null ⇒ anonymous/offline
  - `Title (string)`, `TargetDate (DateTime)` (store UTC midnight; treat as date), `ColorHex (string)`
  - `IncludeCurrentDay (bool)` — true ⇒ count starts at **1** on target day, false ⇒ **0**
  - `CountDown (bool)` — true ⇒ render negatives before `TargetDate`
  - `IsHiddenFromCalendar (bool)`
  - `StopCountingOnEncounter (bool)` — stop indices where the next counter begins
  - `IsPrimary (bool)` — the single global main tracker
  - **Sync metadata:** `LastModifiedUtc (DateTime)`, `SyncStatus`
- **`AppSettings`**: `Id (Guid)`, `UserId (Guid?)`, `StartOfWeek (DayOfWeek)` (default `Monday`), `Language (string)` (default `"vi-VN"`).

### 1.3 Value objects / results (`Annum.Core.Models`)
- **`DateBreakdown`**: `int Years, Months, Days; int TotalDays;` + `override ToString()` producing e.g. `"1 year, 4 months, 15 days"`.
- **`CountResult`**: `int TotalDays; CountDirection Direction; string DisplayText;` (`"500 days passed"` / `"45 days left"`).
- **`CounterOverlay`**: `Guid CounterId; string Title; string ColorHex; int Index; bool IsPrimary;`.
- **`CalendarDayCell`**: `DateOnly SolarDate; int LunarDay, LunarMonth, LunarYear; bool IsLeapMonth; bool IsToday; bool IsCurrentMonth; bool IsHoliday; string? HolidayName; IReadOnlyList<CounterOverlay> Overlays;`.
- **`CalendarMonth`**: `int Year, Month; DayOfWeek StartOfWeek; IReadOnlyList<IReadOnlyList<CalendarDayCell>> Weeks;` (6×7 grid).
- **`LunarDate`**: `int Day, Month, Year; bool IsLeapMonth;`.

### 1.4 Interfaces (`Annum.Core.Interfaces`)
- **Abstractions for infra:**
  - `IDateTimeProvider { DateTimeOffset UtcNow; DateOnly Today; }`
  - `IDayCounterRepository`, `IUserRepository`, `IAppSettingsRepository` — async CRUD + `GetByUserAsync(Guid? userId)`.
  - `IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken); }`
  - `ILunarCalendarConverter { LunarDate SolarToLunar(DateOnly); DateOnly LunarToSolar(LunarDate); }`
  - `IHolidayProvider { IReadOnlyList<Holiday> GetHolidays(int year, string culture); }`
- **Domain service contracts:**
  - `IDayCountingService`, `ICalendarService`, `ISyncService`, `IAuthService`, `ITokenService`, `IPasswordHasher`.

### 1.5 Guards / helpers
- `ColorHex` validation helper (regex `^#(?:[0-9a-fA-F]{6})$`), used by services and API validation.

**Acceptance criteria**
- Compiles. No behavior yet. `DateBreakdown.ToString()` handles singular/plural and zero-parts (`"0 days"`).

**API prompt**
> In `Annum.Core`, create the domain model per Part 1 of the plan: enums (`AuthProvider`, `SyncStatus`, `CountDirection`), entities (`User`, `DayCounterItem`, `AppSettings` — include sync metadata `LastModifiedUtc`/`SyncStatus` on `DayCounterItem`), value objects (`DateBreakdown`, `CountResult`, `CounterOverlay`, `CalendarDayCell`, `CalendarMonth`, `LunarDate`), and interfaces (`IDateTimeProvider`, repository interfaces, `IUnitOfWork`, `ILunarCalendarConverter`, `IHolidayProvider`, and the domain-service contracts `IDayCountingService`/`ICalendarService`/`ISyncService`/`IAuthService`/`ITokenService`/`IPasswordHasher`). Add a `ColorHex` validation helper. Keep the project dependency-free (BCL only), Nullable enabled, English comments. Implement `DateBreakdown.ToString()` with correct singular/plural and localized-agnostic English output for now.

---

## Part 2 — Core: Vietnamese Lunar Calendar + Holidays

**Depends on:** Part 1.
**Goal:** deterministic Solar↔Lunar conversion for the Vietnam timezone and a holiday provider (solar + lunar-derived).

### 2.1 Algorithm
Implement the well-known **Hồ Ngọc Đức** Vietnamese lunar algorithm (astronomical, timezone `UTC+7`). Core helpers:
- `int JdFromDate(int dd, int mm, int yy)` — Julian day number.
- `(int dd,int mm,int yy) JdToDate(int jd)`.
- `int NewMoonDay(int k, double timeZone)` — k-th new moon since 1900-01-06.
- `double SunLongitude(double jdn)`; `int GetSunLongitude(int dayNumber, double timeZone)`.
- `int GetLunarMonth11(int yy, double timeZone)`; `int GetLeapMonthOffset(int a11, double timeZone)`.
- `convertSolar2Lunar` → `LunarDate` (day, month, year, isLeapMonth).
- `convertLunar2Solar` → `DateOnly`.

Encapsulate in `VietnameseLunarCalendar` (pure static/instance math) and expose via `LunarCalendarConverter : ILunarCalendarConverter` (constant `TimeZone = 7.0`).

### 2.2 Holidays (`IHolidayProvider` impl → `VietnameseHolidayProvider`)
- **Fixed solar (vi-VN):** 01-01 New Year, 30-04 Reunification, 01-05 Labour, 02-09 National Day.
- **Lunar-derived:** Tết (lunar 01-01 … 01-03), Hùng Kings (lunar 10-03), optionally lunar 15-08 Mid-Autumn. Convert lunar→solar via the converter for the requested year.
- **en-US variant:** basic US federal holidays (fixed) as a demonstration of culture-driven holidays.
- Return `Holiday { DateOnly Date; string Name; bool IsLunar; }`.

**Acceptance criteria (tested in Part 12)**
- Known checkpoints, e.g. **Tết 2024 = 2024-02-10**, **Tết 2025 = 2025-01-29**; round-trip `solar→lunar→solar` is stable across a multi-year range.

**API prompt**
> In `Annum.Core`, implement the Vietnamese lunar calendar using the Hồ Ngọc Đức astronomical algorithm (timezone UTC+7): create `VietnameseLunarCalendar` with the Julian-day / new-moon / sun-longitude helpers and `convertSolar2Lunar`/`convertLunar2Solar`, then `LunarCalendarConverter : ILunarCalendarConverter`. Also implement `VietnameseHolidayProvider : IHolidayProvider` returning fixed solar VN holidays plus lunar-derived ones (Tết lunar 1/1–1/3, Hùng Kings lunar 10/3, Mid-Autumn lunar 15/8) converted to solar for the requested year, and a minimal en-US fixed-holiday set. English comments. The code must be pure/deterministic (no `DateTime.Now`). Ensure Tết 2024 resolves to 2024-02-10 and 2025 to 2025-01-29.

---

## Part 3 — Core: Day-Counting & Date-Breakdown Services

**Depends on:** Parts 1–2.
**Goal:** the numbers that power the **Total Days** and **Date Breakdown** tabs and the widgets.

### 3.1 Counting semantics (single counter `T`, date `D`, both `DateOnly`)
```
dayDelta = D.DayNumber - T.TargetDate.DayNumber       // whole days, signed

Forward (D >= TargetDate):
    index = dayDelta + (IncludeCurrentDay ? 1 : 0)
    // D == TargetDate  -> IncludeCurrentDay ? 1 : 0
    // D == TargetDate+1 -> IncludeCurrentDay ? 2 : 1

Backward (D < TargetDate):
    if CountDown:  index = dayDelta          // negative: -1, -2, ...
    else:          no index (counter not active before target)
```

### 3.2 `IDayCountingService`
- `int GetIndexForDate(DayCounterItem counter, DateOnly date)` — the rule above.
- `CountResult GetCountForToday(DayCounterItem counter)` — uses `IDateTimeProvider.Today`:
  - `Today >= TargetDate` ⇒ `Direction=Passed`, `TotalDays=forward index`, text `"{n} day(s) passed"`.
  - `Today <  TargetDate` ⇒ `Direction=Remaining`, `TotalDays=(TargetDate-Today).Days`, text `"{n} day(s) left"`.
  - `Today == TargetDate` (with `IncludeCurrentDay` nuance) ⇒ handle "today" text.
- `DateBreakdown GetBreakdown(DayCounterItem counter)` — calendar-aware Y/M/D between `TargetDate` and `Today` (absolute value; direction available separately).

### 3.3 Calendar-aware breakdown algorithm
```
(a, b) = ordered(min(target,today), max(target,today))
years  = b.Year  - a.Year
months = b.Month - a.Month
days   = b.Day   - a.Day
if days < 0:  months -= 1; days += DaysInMonth(year,month just before b)
if months < 0: years -= 1; months += 12
TotalDays = b.DayNumber - a.DayNumber
```
Handle leap years and end-of-month correctly (borrow uses the length of the month preceding `b`).

**Acceptance criteria (Part 12)**
- `IncludeCurrentDay` true/false flips the target-day index between 1 and 0.
- Countdown yields `-1` the day before target.
- Breakdown: `2020-01-31 → 2020-03-01` etc. edge cases produce correct Y/M/D.

**API prompt**
> In `Annum.Core`, implement `DayCountingService : IDayCountingService` per Part 3: `GetIndexForDate` (forward = dayDelta + IncludeCurrentDay flag; backward = negative only when CountDown, else none), `GetCountForToday` (Passed/Remaining/Today with display text using `IDateTimeProvider.Today`), and `GetBreakdown` using the calendar-aware Years/Months/Days borrow algorithm with correct leap-year/month-length handling. Inject `IDateTimeProvider`. Pure logic, English comments. No direct `DateTime.Now`.

---

## Part 4 — Core: Calendar Engine & Encounter/Overlay Logic *(crucial)*

**Depends on:** Parts 1–3.
**Goal:** build a month grid where each day cell carries lunar date, holiday, today-flag, and the **counter index overlays** per the encounter rules.

### 4.1 `ICalendarService`
`CalendarMonth BuildMonth(int year, int month, IReadOnlyList<DayCounterItem> counters, AppSettings settings)`

Steps:
1. Compute the 6×7 grid boundaries from `settings.StartOfWeek` (leading days from prev month, trailing from next). Mark `IsCurrentMonth`.
2. For each cell: fill lunar date (`ILunarCalendarConverter`), holiday (`IHolidayProvider` by `settings.Language`), `IsToday` (`IDateTimeProvider`).
3. Compute overlays (below) only for counters with `IsHiddenFromCalendar == false`.

### 4.2 Encounter / overlay algorithm
```
visible = counters.Where(c => !c.IsHiddenFromCalendar)
                   .OrderBy(c => c.TargetDate).ThenByDescending(IsPrimary).ThenBy(Id)

// End boundary for a "stop on encounter" counter = TargetDate of the
// next counter strictly later in the sorted list; else +infinity.
for each counter Ti:
    nextLater = first Tj in visible with Tj.TargetDate > Ti.TargetDate  (or none)
    Ti.endBoundary = (Ti.StopCountingOnEncounter && nextLater != null)
                        ? nextLater.TargetDate
                        : DateOnly.MaxValue

for each grid day D in [firstVisibleDay .. lastVisibleDay]:
    overlays = []
    for each counter Ti:
        // FORWARD region: [TargetDate, endBoundary)  -- half-open, so Tj "takes over" exactly at its start
        if D >= Ti.TargetDate && D < Ti.endBoundary:
            overlays.add( CounterOverlay(index = forwardIndex(Ti,D), color=Ti.ColorHex, ...) )
        // BACKWARD region (countdown): D < TargetDate, bounded to the visible grid to avoid runaway
        else if Ti.CountDown && D < Ti.TargetDate && D >= firstVisibleDay:
            overlays.add( CounterOverlay(index = dayDelta(negative), ...) )
    cell.Overlays = overlays.OrderBy(o => !o.IsPrimary).ThenBy(o => targetDateOf(o))
```

**Rule proofs the tests must lock in:**
- **StopCountingOnEncounter = true:** `T1` renders on `[T1.Target, T2.Target)`; the day `== T2.Target` shows **only T2** (T1 handed off). Half-open interval guarantees the exact hand-off.
- **StopCountingOnEncounter = false:** days at/after `T2.Target` show **both** `T1` and `T2` overlays in their own colors in the same cell.
- **CountDown = true:** cells before `TargetDate` show `-1, -2, …` in the counter's color.
- **IsHiddenFromCalendar = true:** contributes **no** overlay (but still counts in Parts 3/tabs).

**Acceptance criteria (Part 12)** — see §12 encounter matrix.

**API prompt**
> In `Annum.Core`, implement `CalendarService : ICalendarService` per Part 4. Build a 6×7 month grid honoring `AppSettings.StartOfWeek`, fill each `CalendarDayCell` with lunar date (via `ILunarCalendarConverter`), holiday (via `IHolidayProvider` using `AppSettings.Language`), and `IsToday`/`IsCurrentMonth`. Then compute counter overlays using the encounter algorithm: sort visible counters by TargetDate; each `StopCountingOnEncounter` counter's forward region is the half-open interval `[TargetDate, nextLaterCounter.TargetDate)` so the later counter takes over exactly at its start; non-stopping counters render into every day at/after their target (both overlays coexist in one cell); countdown counters render negative indices before their target, bounded to the visible grid. Reuse `IDayCountingService.GetIndexForDate`. Inject `IDateTimeProvider`, `ILunarCalendarConverter`, `IHolidayProvider`. English comments, pure/deterministic.

---

## Part 5 — Infrastructure: EF Core, DbContext, Repositories, Migrations

**Depends on:** Part 1.
**Goal:** SQLite persistence behind Core's repository interfaces, provider-swappable via DI.

**Deliverables**
- `AnnumDbContext : DbContext` with `DbSet<User>`, `DbSet<DayCounterItem>`, `DbSet<AppSettings>`; `IEntityTypeConfiguration<>` per entity (Guid keys, `ColorHex` maxlen, indexes on `UserId`, unique index enforcing **one `IsPrimary` per user** via filtered index).
- Repository implementations: `DayCounterRepository`, `UserRepository`, `AppSettingsRepository`, plus `EfUnitOfWork : IUnitOfWork`.
- `DateTimeProvider : IDateTimeProvider` (real clock).
- `DependencyInjection.AddAnnumInfrastructure(this IServiceCollection, Action<DbContextOptionsBuilder> configure)` — **provider passed in by caller**, so swapping SQLite→Postgres is one line in API/Mobile.
- EF Core migrations (`InitialCreate`) for SQLite.

**Provider-swap requirement:** `AddAnnumInfrastructure` must **not** hardcode `UseSqlite`. Callers do:
```csharp
services.AddAnnumInfrastructure(opt => opt.UseSqlite(connString));
// later: opt => opt.UseNpgsql(...) or opt.UseSqlServer(...)
```

**Acceptance criteria**
- `dotnet ef migrations add InitialCreate` + `database update` produce a working SQLite file.
- Repository CRUD round-trips (covered in Part 12 with `:memory:`).

**API prompt**
> In `Annum.Infrastructure`, implement EF Core persistence per Part 5: `AnnumDbContext` with entity configurations (Guid keys, ColorHex length limit, UserId indexes, a filtered unique index enforcing one IsPrimary per user), repository implementations for the three Core repository interfaces, `EfUnitOfWork : IUnitOfWork`, and `DateTimeProvider : IDateTimeProvider`. Provide `AddAnnumInfrastructure(IServiceCollection, Action<DbContextOptionsBuilder>)` that takes the provider from the caller (no hardcoded UseSqlite) so the DB is swappable. Add the initial SQLite migration and the exact `dotnet ef` commands. English comments.

---

## Part 6 — Infrastructure + API: Authentication (Local / Google / Facebook) + JWT

**Depends on:** Parts 1, 5.
**Goal:** issue app JWTs for three providers; keep verification in Infrastructure, HTTP in API.

**Design**
- **Local:** `IPasswordHasher` via PBKDF2 (`Rfc2898DeriveBytes`, SHA-256, salt + iterations, stored as single string). `AuthService.RegisterAsync` / `LoginAsync`.
- **External (Google/Facebook):** client performs OAuth and sends the provider token to the API. API **verifies**:
  - Google: validate `id_token` (`Google.Apis.Auth.GoogleJsonWebSignature`).
  - Facebook: validate access token via Graph `/me` + `/debug_token`.
  - On success, upsert `User` (`AuthProvider`, `ExternalId`, `Email`) and issue app JWT.
- **`ITokenService`/`JwtTokenService`:** signs JWT (issuer/audience/key from config), includes `sub=UserId`, `email`, `provider`.
- Config keys: `Jwt:Issuer/Audience/Key/ExpiryMinutes`, `Auth:Google:ClientId`, `Auth:Facebook:AppId/AppSecret`. Use user-secrets in dev.

**API surface (implemented in Part 7 wiring, defined here):**
- `POST /api/auth/register` (email, password) → JWT
- `POST /api/auth/login` (email, password) → JWT
- `POST /api/auth/external` (provider, token) → JWT

**Acceptance criteria**
- Password hash verify round-trips; wrong password fails.
- JWT validates against the configured signing params.
- External verification is behind an interface so tests can fake it.

**API prompt**
> Implement authentication per Part 6. In `Annum.Infrastructure`: `PasswordHasher : IPasswordHasher` (PBKDF2/Rfc2898, SHA-256, salted, versioned string format), `JwtTokenService : ITokenService` (config-driven issuer/audience/key), `AuthService : IAuthService` supporting local register/login and external Google/Facebook (Google via `Google.Apis.Auth` id_token verification; Facebook via Graph token debug) behind an `IExternalTokenVerifier` interface so it's fakeable in tests. Upsert users on external login. Register everything in `AddAnnumInfrastructure`/a new `AddAnnumAuth`. Read config from `Jwt:*` and `Auth:*`. English comments, no secrets in code.

---

## Part 7 — API: Controllers, DTOs, DI, Swagger, JWT middleware

**Depends on:** Parts 5–6.
**Goal:** the backend server that the Web and Mobile clients call.

**Deliverables**
- `Program.cs`: `AddAnnumInfrastructure(opt => opt.UseSqlite(...))`, `AddAnnumAuth`, `AddAuthentication().AddJwtBearer(...)`, CORS for the WASM origin, Swagger, `AddControllers`.
- DTOs (`Annum.API.Contracts` or shared — see Part 8): `DayCounterDto`, `AppSettingsDto`, `AuthRequest/Response`, `ExternalAuthRequest`.
- Controllers:
  - `AuthController` (`register`, `login`, `external`).
  - `CountersController` (CRUD, `[Authorize]`, scoped to `sub` claim; "first counter becomes IsPrimary"; enforce single-primary toggle server-side).
  - `SettingsController` (get/update).
  - `SyncController` (Part 8).
- Global exception handling + validation (ColorHex, non-empty Title).

**Acceptance criteria**
- Swagger UI lists all endpoints; `[Authorize]` endpoints reject anonymous.
- Creating the first counter for a user sets `IsPrimary=true`; setting a new primary clears the old.

**API prompt**
> In `Annum.API`, wire `Program.cs` (AddAnnumInfrastructure with UseSqlite, AddAnnumAuth, JwtBearer auth, CORS for the Blazor origin, Swagger, controllers) and implement `AuthController`, `CountersController` ([Authorize], user-scoped via the `sub` claim, first-counter-becomes-primary, single-primary invariant on update), `SettingsController`, and DTOs mapping to/from Core entities. Add request validation (ColorHex regex, non-empty Title) and a global exception handler returning ProblemDetails. English comments.

---

## Part 8 — Core + API: Offline → Server Synchronization

**Depends on:** Parts 5, 7.
**Goal:** anonymous local data flows up to the server on login; server changes flow down.

**Contracts (`Annum.Core.Contracts` — shared by clients & server)**
- `SyncItemDto` = `DayCounterItem` fields + `LastModifiedUtc` + `SyncStatus`.
- `SyncPushRequest { List<SyncItemDto> Changes; }`
- `SyncPullResponse { List<SyncItemDto> Items; DateTime ServerTimeUtc; }`
- `ISyncService` (Core): `Task<SyncResult> SyncAsync(...)` describing the client-side merge contract.

**Flow (client responsibility, contract defined here)**
1. **On login:** stamp all local anonymous rows with the new `UserId`; mark `PendingCreate/Update`.
2. **Push:** `POST /api/sync` with pending changes. Server upserts by `Id` (client Guid = server Guid → no remapping). Deletes honored via `PendingDelete`.
3. **Pull:** `GET /api/sync?since={utc}` returns rows changed since the client's last sync.
4. **Merge:** **last-write-wins by `LastModifiedUtc`**; mark reconciled rows `Synced`. Preserve the single-primary invariant (server is authoritative; if two claim primary, newest wins).

**Server (`SyncController`)**
- `POST /api/sync` (upsert batch, `[Authorize]`, scope to `sub`).
- `GET /api/sync?since=` (changed rows).

**Acceptance criteria (Part 12)**
- Anonymous rows adopt `UserId` on login and push successfully.
- Conflicting edits resolve by newest `LastModifiedUtc`.
- Single-primary invariant holds after merge.

**API prompt**
> Implement synchronization per Part 8. In `Annum.Core.Contracts` add `SyncItemDto`, `SyncPushRequest`, `SyncPullResponse`, and refine `ISyncService` with a documented merge contract (assign UserId to anonymous rows on login; push pending; pull-since; last-write-wins by LastModifiedUtc; preserve single-primary). In `Annum.API` add `SyncController` with `POST /api/sync` (authorized batch upsert-by-Guid, honoring PendingDelete, scoped to the `sub` claim) and `GET /api/sync?since=`. English comments.

---

## Part 9 — Web: Blazor WebAssembly (4 tabs + offline + sync)

**Depends on:** Parts 1–4, 7–8.
**Goal:** the web UI with the day-counter front and center.

**Deliverables**
- DI: register Core services (`DayCountingService`, `CalendarService`, converters) — **reused directly in WASM**, plus `IDateTimeProvider` browser impl, `HttpClient` to API, `Blazored.LocalStorage`.
- **Offline store:** `ILocalCounterStore` backed by LocalStorage/IndexedDB; anonymous CRUD works offline. On login, invoke the sync flow (Part 8) against the API.
- **Navigation = 4 priority tabs:**
  1. **Total Days (default home):** big number for the **Primary** counter — `"500 days passed"` / `"45 days left"` (via `IDayCountingService.GetCountForToday`).
  2. **Date Breakdown:** `"1 year, 4 months, 15 days"` from `GetBreakdown` for the Primary counter.
  3. **Counter List:** full CRUD, toggle visibility/primary/countdown; **first counter auto-`IsPrimary`**.
  4. **Calendar:** interactive month via `ICalendarService.BuildMonth`; renders lunar dates, holidays, today, and **counter overlays in their `ColorHex`** per encounter logic; language switch (en-US/vi-VN) + start-of-week from `AppSettings`.
- **Localization:** `.resx` (`en-US`, `vi-VN`) via `IStringLocalizer`.

**Acceptance criteria**
- Runs offline anonymously; logging in syncs local data up.
- Calendar visually shows overlap (two colored indices in one cell) and hand-off (stop-on-encounter).

**API prompt**
> Build `Annum.Web` (Blazor WASM) per Part 9. Register the Core services directly for reuse, a browser `IDateTimeProvider`, a typed `HttpClient` to `Annum.API`, and `Blazored.LocalStorage`. Implement `ILocalCounterStore` (offline anonymous CRUD) and a login-triggered sync using the Part 8 contracts. Create the four priority tabs (Total Days default home, Date Breakdown, Counter List with CRUD + first-counter-auto-primary, Calendar rendering lunar/holidays/today and counter overlays in ColorHex per encounter logic, with en-US/vi-VN localization via resx and configurable start-of-week). English comments.

---

## Part 10 — Mobile: .NET MAUI (Android) — 4 tabs + local SQLite + sync

**Depends on:** Parts 1–5, 7–8.
**Goal:** the Android app, reusing Core logic and the Infrastructure SQLite stack locally.

**Deliverables**
- MVVM with `CommunityToolkit.Mvvm`. DI in `MauiProgram`: `AddAnnumInfrastructure(opt => opt.UseSqlite(localDbPath))` (local device DB), Core services, `HttpClient` to API, a MAUI `IDateTimeProvider`.
- **Local-first:** anonymous data in on-device SQLite (reusing `AnnumDbContext`). Login triggers sync (Part 8).
- **Same 4 tabs** as Web (Shell tabs): Total Days (home), Date Breakdown, Counter List (CRUD, first-auto-primary), Calendar (encounter overlays, lunar, holidays, localized, start-of-week).
- A `ICounterDataService` shared by app UI **and** widgets (Part 11) so both read the same DB.

**Acceptance criteria**
- App runs on Android emulator; anonymous CRUD persists locally; login syncs to API.

**API prompt**
> Build `Annum.Mobile` (.NET MAUI, net8.0-android) per Part 10. Use CommunityToolkit.Mvvm and Shell tabs. In `MauiProgram` register `AddAnnumInfrastructure` with UseSqlite pointing at an on-device DB path (reuse `AnnumDbContext`), the Core services, a MAUI `IDateTimeProvider`, and a typed `HttpClient` to the API. Implement local-first anonymous CRUD and login-triggered sync (Part 8). Create the four tabs mirroring the Web app (Total Days home, Date Breakdown, Counter List with first-auto-primary, Calendar with encounter overlays/lunar/holidays/localization/start-of-week). Expose a shared `ICounterDataService` that widgets will also consume. English comments.

---

## Part 11 — Mobile: Android Native Widgets *(1x1, 2x1, large A/B/C)*

**Depends on:** Part 10.
**Goal:** home-screen widgets in C# via MAUI Android bindings, refreshing at date change.

**Deliverables (under `Platforms/Android`)**
- `AppWidgetProvider` subclasses:
  - `Widget1x1Provider` — only the day-count number, colored by `ColorHex`.
  - `Widget2x1Provider` — Title + day-count number.
  - `WidgetLargeProvider` (2x2/4x2) — renders **Template A/B/C** from saved config.
- `RemoteViews` built from XML layouts in `Platforms/Android/Resources/layout/` (`widget_1x1.xml`, `widget_2x1.xml`, `widget_large_a.xml`, `widget_large_b.xml`, `widget_large_c.xml`).
- `appwidget-provider` metadata XML in `Platforms/Android/Resources/xml/` (min sizes, `updatePeriodMillis`, `configure` activity, resizeable).
- **Config activity** (`WidgetConfigActivity`): pick an existing counter **or create a new one** (new-from-widget defaults `IsHiddenFromCalendar = true`); store per-widget selection + chosen large-template in `SharedPreferences` keyed by `appWidgetId`.
- **Auto-refresh at date change:** a `BroadcastReceiver` for `ACTION_DATE_CHANGED`/`ACTION_TIME_CHANGED`/`ACTION_TIMEZONE_CHANGED` + a midnight `AlarmManager` that triggers `AppWidgetManager.UpdateAppWidget`.
- Widgets read counters through the shared `ICounterDataService` (Part 10) and compute numbers via Core `IDayCountingService`.

**Large templates**
- **A (Overview):** Primary counter centered + mini list of next 3 upcoming counters.
- **B (Mini Calendar):** compact month highlighting today and the target counter's date (reuse `ICalendarService`).
- **C (Side-by-Side):** the two most critical counters (Primary + next) with equal weight.

**Acceptance criteria**
- Each widget size installs; config activity selects/creates a counter; number recolors by `ColorHex`; widget updates after a simulated date change.

**API prompt**
> In `Annum.Mobile/Platforms/Android`, implement native home-screen widgets per Part 11 using `AppWidgetProvider`, `RemoteViews`, and XML layouts under `Resources/layout` + `appwidget-provider` metadata under `Resources/xml`. Create `Widget1x1Provider` (colored day number), `Widget2x1Provider` (title + number), and `WidgetLargeProvider` supporting Templates A (Overview: primary + next 3), B (Mini Calendar via `ICalendarService`), and C (side-by-side two counters). Add `WidgetConfigActivity` to select an existing counter or create a new one (new-from-widget defaults `IsHiddenFromCalendar=true`), persisting per-`appWidgetId` config in SharedPreferences. Add a BroadcastReceiver (ACTION_DATE_CHANGED/TIME/TIMEZONE) plus an AlarmManager midnight trigger to refresh widgets. Read data via the shared `ICounterDataService` and compute counts via Core `IDayCountingService`. English comments; register providers/receivers/activity in AndroidManifest.

---

## Part 12 — Tests: xUnit + FluentAssertions (isolated DB)

**Depends on:** all prior Parts (grows alongside them).
**Goal:** comprehensive, deterministic coverage — especially the encounter logic.

### 12.1 Setup
- `FakeDateTimeProvider : IDateTimeProvider` with a settable `Today` — **all date-dependent tests use it**.
- Repository/API tests use an **isolated DB**: SQLite `:memory:` with a kept-open shared connection (relational parity), created/dropped per test class. (Prefer SQLite `:memory:` over EF InMemory so constraints/indexes are exercised.)
- Optional API integration via `WebApplicationFactory` (Part 7) using the in-memory SQLite.

### 12.2 Test matrix
- **Counting (`DayCountingService`):** IncludeCurrentDay true→1 / false→0 at target; forward increments; countdown gives −1 the day before; Passed/Remaining/Today text.
- **Breakdown:** month-borrow, leap-year (`2020-02-29`), end-of-month (`Jan 31 → Mar 1`), same-date = `0 days`.
- **Lunar:** Tết 2024=2024-02-10, 2025=2025-01-29; solar→lunar→solar round-trip stability over 2000–2100 sample; leap-month case.
- **Holidays:** VN fixed + lunar-derived land on correct solar dates for a given year; culture switch changes the set.
- **Encounter / overlay (the crucial suite):**
  1. **Stop=true hand-off:** `T1@D`, `T2@D+3`, both stop-on-encounter. Cells `D..D+2` show T1 (0/1..), cell `D+3` shows **only T2** index 0/1.
  2. **Stop=false overlap:** same dates, stop=false. Cells `≥D+3` show **both** T1 and T2 overlays with their own colors/indices.
  3. **Countdown before target:** cells before `T.Target` show `-1,-2,…` in color.
  4. **Hidden counter:** `IsHiddenFromCalendar=true` ⇒ no overlay, but still counts in Total Days/Breakdown.
  5. **Chain hand-off:** T1→T2→T3 all stop=true render correct disjoint intervals.
  6. **Primary ordering:** overlays ordered primary-first within a cell.
- **Repositories:** CRUD round-trip; single-primary filtered-unique index enforced.
- **Sync:** anonymous rows get UserId on login; push/pull upsert by Guid; last-write-wins conflict; single-primary preserved after merge.

**Acceptance criteria**
- `dotnet test` green; encounter suite asserts exact indices, colors, and cell membership.
- No test touches the dev/prod DB file.

**API prompt**
> In `Annum.Tests`, write xUnit + FluentAssertions tests per Part 12. Add `FakeDateTimeProvider` (settable Today) and a SQLite `:memory:` fixture (shared kept-open connection, migrated per class) for repository/sync tests — never the dev DB. Cover: counting (IncludeCurrentDay 1/0, forward increments, countdown −1, Passed/Remaining text), calendar-aware breakdown edge cases (leap year, month borrow, same-date), lunar checkpoints (Tết 2024/2025) + round-trip, holidays, and the full encounter matrix (stop-on-encounter hand-off with half-open interval, non-stopping overlap showing both overlays, countdown negatives, hidden-counter exclusion, T1→T2→T3 chain, primary-first ordering). Add repository single-primary constraint and sync last-write-wins tests. English comments.

---

## Appendix A — Suggested folder layout

```
Annum/
├─ Annum.sln
├─ Directory.Build.props
├─ docs/
│  ├─ IMPLEMENTATION_PLAN.md   ← architecture + backlog (this file, source of truth)
│  ├─ STATUS.md                ← running board (per-story status; see Appendix D)
│  └─ stories/                 ← P00-*.md … P12-*.md (self-contained BMAD stories)
├─ src/
│  ├─ Annum.Core/            Entities, Enums, Models, Interfaces, Contracts, Services, Calendar
│  ├─ Annum.Infrastructure/  Persistence(DbContext, Configurations, Migrations), Repositories, Auth, Time
│  ├─ Annum.API/             Program.cs, Controllers, Contracts(DTOs), appsettings
│  ├─ Annum.Web/             Pages(Tabs), Services(LocalStore, ApiClient, Sync), wwwroot, Resources(resx)
│  └─ Annum.Mobile/          App.xaml, MauiProgram, Views, ViewModels, Services,
│     └─ Platforms/Android/  Widgets, Resources/layout, Resources/xml, WidgetConfigActivity
└─ tests/
   └─ Annum.Tests/           Core/, Infrastructure/, Api/, Fakes/
```

## Appendix B — Key invariants (assert everywhere)
1. **Single primary** per user (DB filtered-unique index + service guard + sync reconciliation).
2. **First counter auto-primary** on create (API + both clients).
3. **Client-Guid = Server-Guid** (no id remapping on sync).
4. **Half-open forward interval** `[Target, nextTarget)` for stop-on-encounter (exact hand-off).
5. **Deterministic time** — no `DateTime.Now` outside `IDateTimeProvider` implementations.
6. **Provider-agnostic Infrastructure** — DB provider chosen only at the DI call site.

## Appendix C — References
- Vietnamese lunar algorithm: Hồ Ngọc Đức, *Âm lịch Việt Nam* (astronomical, TZ = UTC+7).
- EF Core provider swap: `Microsoft.EntityFrameworkCore.{Sqlite,SqlServer}`, `Npgsql.EntityFrameworkCore.PostgreSQL`.
- Android widgets: `AppWidgetProvider`, `RemoteViews`, `appwidget-provider` metadata, `AppWidgetManager.UpdateAppWidget`.
- Google id_token verification: `Google.Apis.Auth.GoogleJsonWebSignature`.

## Appendix D — Lightweight BMAD templates

### D.1 Story file template (`docs/stories/P##-<slug>.md`)

```markdown
# Story P01 — Core: Entities, Enums, Value Objects, Interfaces

- **Status:** Draft            <!-- Draft | Approved | InProgress | Review | Done -->
- **Part / Epic:** 1
- **Depends on:** P00
- **Owner:** <you / dev agent>

## Goal
<one sentence — copied from the Part>

## Context / Dev Notes  (self-contained — do NOT require opening other files)
- **Projects/paths to touch:** `src/Annum.Core/{Entities,Enums,Models,Interfaces,Contracts}`
- **Invariants in force (from Appendix B):**
  - No `DateTime.Now` outside `IDateTimeProvider` implementations.
  - Client-Guid = Server-Guid (no id remapping).
  - Single primary per user.
- **Decisions carried from the plan:** <e.g. contracts live in `Annum.Core.Contracts`, not a separate project>
- **Conventions:** Nullable enabled, English comments, BCL-only in Core.

## Tasks / Subtasks
- [ ] <task 1>
- [ ] <task 2>
- [ ] <task 3>

## Acceptance Criteria  (= this story's Definition of Done)
- <copied / expanded from the Part's acceptance criteria>

## Tests (QA gate — from Part 12)
- [ ] <which Part 12 tests cover this story / to be added>

## Implementation Prompt (paste to API)
> <the Part's ready-to-paste API prompt, verbatim>

## Change Log / Decisions
- YYYY-MM-DD — <what changed / decision taken during implementation>
```

### D.2 Board template (`docs/STATUS.md`)

```markdown
# Annum — Implementation Status

Legend: ⬜ Todo · 🟦 InProgress · 🟨 Review · ✅ Done · — n/a

| Story | Part | Title                              | Status | Tests | Notes |
|-------|------|------------------------------------|:------:|:-----:|-------|
| P00   | 0    | Solution & project scaffolding     |   ⬜   |  —    |       |
| P01   | 1    | Core: entities/enums/interfaces    |   ⬜   |  ⬜   |       |
| P02   | 2    | Core: lunar calendar + holidays    |   ⬜   |  ⬜   |       |
| P03   | 3    | Core: counting + breakdown         |   ⬜   |  ⬜   |       |
| P04   | 4    | Core: calendar + encounter overlay |   ⬜   |  ⬜   |       |
| P05   | 5    | Infra: EF Core + repositories      |   ⬜   |  ⬜   |       |
| P06   | 6    | Auth: Local/Google/Facebook + JWT  |   ⬜   |  ⬜   |       |
| P07   | 7    | API: controllers + DI + Swagger    |   ⬜   |  ⬜   |       |
| P08   | 8    | Offline → server sync              |   ⬜   |  ⬜   |       |
| P09   | 9    | Web: Blazor WASM (4 tabs)          |   ⬜   |  —    |       |
| P10   | 10   | Mobile: MAUI Android (4 tabs)      |   ⬜   |  —    |       |
| P11   | 11   | Mobile: native widgets             |   ⬜   |  —    |       |
| P12   | 12   | Tests: xUnit + FluentAssertions    |   ⬜   |  —    |       |

_Last updated: <date>_
```

> **Note:** Part 12 (tests) grows alongside earlier stories — its per-story test rows are tracked in the **Tests** column above, not deferred to the end.
```
