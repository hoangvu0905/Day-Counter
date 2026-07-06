# Annum — Lunar & Day Counter

> **Vietnamese:** *Lịch Đếm Ngày — Annum*

A personalized **day-counting** app — track how many days have *passed* since, or *remain* until, the dates that matter to you — backed by a full **Solar ⇄ Vietnamese Lunar** calendar with holidays and per-day counter overlays.

Built as a single **Clean Architecture** .NET solution whose pure domain logic is reused, unchanged, across a **Web (Blazor WebAssembly)** client, an **Android (.NET MAUI)** app with **native home-screen widgets**, and an **ASP.NET Core Web API** with offline → server sync.

**Status:** feature-complete (Parts 0–12). **75 automated tests, all green** across the backend and web/domain logic — see [`docs/STATUS.md`](docs/STATUS.md). The Android app compiles against the Android toolchain and is exercised manually on device/emulator.

---

## Features

- **Day counting** — for each counter, see *"500 days passed"* or *"45 days left"*, with per-counter options:
  - `IncludeCurrentDay` — whether the target day itself counts as day **1** or **0**.
  - `CountDown` — render negative indices (`-1, -2, …`) before the target date.
  - `IsPrimary` — the single global main tracker shown front-and-centre.
- **Calendar-aware date breakdown** — *"1 year, 4 months, 15 days"*, with correct leap-year and month-length borrowing.
- **Vietnamese lunar calendar** — deterministic Solar ⇄ Lunar conversion via the **Hồ Ngọc Đức** astronomical algorithm (timezone UTC+7), plus holidays (Tết, Hùng Kings, Mid-Autumn, fixed solar VN dates, and a minimal en-US set).
- **Calendar with counter overlays ("encounter" logic)** — a month grid where each day cell carries its lunar date, holiday, and colored counter indices. Counters can *hand off* to one another (half-open `[Target, nextTarget)` intervals) or *overlap* in the same cell — see [Domain concepts](#domain-concepts).
- **Authentication** — Local (PBKDF2), Google (`id_token` verification), and Facebook (Graph token) sign-in, all issuing app JWTs.
- **Offline-first + sync** — anonymous data lives locally (browser storage / on-device SQLite) and flows up to the server on login. Merge is **last-write-wins** by `LastModifiedUtc`; client-generated GUIDs mean **no id remapping**.
- **Android native widgets** — `1×1`, `2×1`, and large `A/B/C` templates, a configuration activity, and auto-refresh at date change.
- **Localization** — `en-US` / `vi-VN`, with a configurable start-of-week.

## Architecture

Dependencies point **inward**. `Annum.Core` is pure, deterministic, and dependency-free (BCL only) — no `DateTime.Now`, no database, no HTTP — which is exactly what lets the counting and calendar logic be reused across Web, Mobile, and Widgets and be trivially unit-tested.

```
                         ┌────────────────┐
                         │   Annum.Core   │  Entities · Enums · Models ·
                         │   (no deps)    │  Interfaces · Contracts ·
                         └───────┬────────┘  Calendar · Domain Services
                                 │
         ┌───────────────┬───────┴───────┬────────────────────┐
         │               │               │                    │
┌────────▼───────┐ ┌─────▼─────────┐ ┌───▼──────────┐ ┌───────▼────────┐
│ Annum.Infra    │ │  Annum.Web    │ │ Annum.Mobile │ │  Annum.Tests   │
│ EF Core/SQLite │ │ Blazor WASM   │ │ .NET MAUI    │ │ xUnit +        │
│ repos · auth · │ │ 4 tabs ·      │ │ SQLite local │ │ FluentAssert · │
│ sync · JWT     │ │ offline+sync  │ │ sync·widgets │ │ isolated DB    │
└────────┬───────┘ └───────────────┘ └──────┬───────┘ └────────────────┘
         │                                   │
┌────────▼───────┐                           │ (HTTP sync)
│  Annum.API     │◄──────────────────────────┘
│ Web API · JWT  │◄─────────── Annum.Web (HTTP)
│ CORS · Swagger │
└────────────────┘
```

| Project | Target | Role |
|---|---|---|
| **`Annum.Core`** | `net8.0` | Domain: entities, enums, value objects, interfaces, sync contracts, lunar calendar, counting & calendar services. No dependencies. |
| **`Annum.Infrastructure`** | `net8.0` | EF Core (SQLite) `DbContext`, configurations & migrations, repositories, PBKDF2/JWT/external auth, server-side sync, real clock. **DB provider is chosen by the caller** — swapping SQLite → SQL Server/PostgreSQL is one DI line. |
| **`Annum.API`** | `net8.0` | ASP.NET Core Web API — controllers, DTOs, JWT bearer auth, CORS, Swagger. |
| **`Annum.Web`** | `net8.0` | Blazor WebAssembly — 4 tabs, offline local store, login-triggered sync, localization. Reuses Core services directly in the browser. |
| **`Annum.Mobile`** | `net10.0-android` | .NET MAUI (Android) — 4 tabs (MVVM), on-device SQLite via Infrastructure, sync, native widgets. |
| **`Annum.Tests`** | `net8.0` | xUnit + FluentAssertions; isolated SQLite `:memory:`; API integration via `WebApplicationFactory`. |

> **Note on frameworks:** the shared libraries, API, Web, and tests target **`net8.0`**; only `Annum.Mobile` targets **`net10.0-android`** (this machine's MAUI/Android workloads are on the .NET 10 band). The repo pins the SDK to **10.0.204** via [`global.json`](global.json) — the .NET 10 SDK builds the `net8.0` projects fine.

## Tech stack

.NET 8 · Clean Architecture · EF Core 8 (SQLite) · ASP.NET Core Web API · Blazor WebAssembly · .NET MAUI (Android + native widgets) · xUnit + FluentAssertions

Key packages: `Microsoft.EntityFrameworkCore.Sqlite` 8, `System.IdentityModel.Tokens.Jwt`, `Google.Apis.Auth`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Swashbuckle.AspNetCore`, `Blazored.LocalStorage`, `CommunityToolkit.Mvvm`, `FluentAssertions`.

## Getting started

### Prerequisites

- **.NET SDK ≥ 10.0.204** (pinned in `global.json`; `rollForward: latestFeature`).
- *For the mobile app only:* the **MAUI workload** and the **Android SDK, API level 36**.
  ```bash
  dotnet workload restore        # installs the MAUI Android workload
  ```

### Build & test (backend + web)

A solution filter, [`Annum.NonMobile.slnf`](Annum.NonMobile.slnf), excludes the MAUI project so you can build and test everything else **without** the Android workload:

```bash
dotnet build Annum.NonMobile.slnf
dotnet test  Annum.NonMobile.slnf     # 75 tests
```

(`dotnet build Annum.sln` builds the full solution, including `Annum.Mobile` — that requires the MAUI/Android workload.)

### Run the API

```bash
dotnet run --project src/Annum.API
```

The SQLite database (`annum.db`) is created and **migrations are applied automatically on startup**. In `Development`, Swagger UI is served at **`/swagger`**. Default dev URLs: `https://localhost:7182` and `http://localhost:5098`.

### Run the Web app

```bash
dotnet run --project src/Annum.Web
```

Default dev URLs: `https://localhost:7053` and `http://localhost:5164`.

> **⚠ Line up the ports.** Out of the box the three ends don't agree, so wire them together for local dev:
> - **Web → API:** `src/Annum.Web/wwwroot/appsettings.json` (`ApiBaseUrl`) points at `https://localhost:7233/`.
> - **API URL:** the API actually serves on `7182` (above).
> - **API CORS:** `src/Annum.API/appsettings.json` (`Cors:AllowedOrigins`) allows `7777` / `5555`.
>
> The simplest fix: run the API on the port the clients already expect, and allow the Web origin:
> ```bash
> dotnet run --project src/Annum.API --urls "https://localhost:7233;http://localhost:5098"
> ```
> then add `"https://localhost:7053"` to `Cors:AllowedOrigins` in the API's `appsettings.json`.

### Run the Android app

```bash
dotnet build src/Annum.Mobile/Annum.Mobile.csproj
# then deploy/run from Visual Studio or `dotnet build -t:Run` to an emulator/device
```

If your default Android SDK lacks **API 36**, point the build at one that has it:

```bash
dotnet build src/Annum.Mobile/Annum.Mobile.csproj -p:AndroidSdkDirectory=<path-to-sdk-with-api-36>
```

The app reaches a locally-running API via the Android emulator loopback `https://10.0.2.2:7233/` (configured in `src/Annum.Mobile/MauiProgram.cs`); adjust it for a physical device.

## Configuration

API settings live in `src/Annum.API/appsettings.json`:

| Section | Purpose |
|---|---|
| `ConnectionStrings:Default` | SQLite connection (default `Data Source=annum.db`). Swap the provider in `Program.cs` for SQL Server/PostgreSQL. |
| `Jwt:Issuer` / `Audience` / `Key` / `ExpiryMinutes` | App JWT signing & validation. |
| `Auth:Google:ClientId` | Google `id_token` verification. |
| `Auth:Facebook:AppId` / `AppSecret` | Facebook Graph token verification. |
| `Cors:AllowedOrigins` | Origins allowed to call the API (empty ⇒ allow any). |

> **Secrets:** the committed `Jwt:Key` is a **development placeholder**. Provide real values via **user-secrets** or environment variables in any shared or production environment — never commit secrets.

### Database migrations

Migrations are applied at startup, so day-to-day you don't run anything. To add one (an `AnnumDbContextFactory` supplies the design-time context):

```bash
dotnet ef migrations add <Name> \
  --project src/Annum.Infrastructure \
  --startup-project src/Annum.API
```

## API reference

All routes are `api/[controller]`. Auth endpoints are anonymous; everything else requires a `Bearer` JWT and is scoped to the caller's `sub` claim.

| Method | Route | Auth | Description |
|---|---|:---:|---|
| `POST` | `/api/auth/register` | — | Register (email + password) → JWT |
| `POST` | `/api/auth/login` | — | Log in → JWT |
| `POST` | `/api/auth/external` | — | External sign-in (Google/Facebook token) → JWT |
| `GET` | `/api/counters` | ✔ | List the user's counters |
| `GET` | `/api/counters/{id}` | ✔ | Get one counter |
| `POST` | `/api/counters` | ✔ | Create (first counter becomes `IsPrimary`) |
| `PUT` | `/api/counters/{id}` | ✔ | Update (single-primary invariant enforced) |
| `DELETE` | `/api/counters/{id}` | ✔ | Delete |
| `GET` | `/api/settings` | ✔ | Get app settings (start-of-week, language) |
| `PUT` | `/api/settings` | ✔ | Update app settings |
| `POST` | `/api/sync` | ✔ | Push a batch of changes (upsert-by-GUID, honors deletes) |
| `GET` | `/api/sync?since={utc}` | ✔ | Pull rows changed since a timestamp |

## Domain concepts

**Counting semantics** (single counter `T`, date `D`, both `DateOnly`):

```
dayDelta = D - T.TargetDate                      // whole signed days

Forward  (D >= TargetDate):  index = dayDelta + (IncludeCurrentDay ? 1 : 0)
Backward (D <  TargetDate):  index = CountDown ? dayDelta   // -1, -2, …
                                               : (inactive)
```

**Encounter / overlay logic** — the standout piece. Visible counters are sorted by target date; a counter with `StopCountingOnEncounter` renders over the **half-open interval `[TargetDate, nextCounter.TargetDate)`**, so the next counter takes over *exactly* on its start day (a clean hand-off). Non-stopping counters instead **coexist** — the same cell shows both colored indices. Countdown counters paint negative indices before their target; hidden counters (`IsHiddenFromCalendar`) contribute no overlay but still count in the totals.

**Invariants held everywhere** (DB constraint + service guard + sync reconciliation):

1. **One primary** counter per user.
2. **First counter auto-becomes primary** on create.
3. **Client GUID = server GUID** — no id remapping on sync.
4. **Half-open forward interval** for stop-on-encounter hand-off.
5. **Deterministic time** — no `DateTime.Now` outside `IDateTimeProvider` implementations.
6. **Provider-agnostic Infrastructure** — the DB provider is chosen only at the DI call site.

## Project layout

```
Annum/
├─ Annum.sln
├─ Annum.NonMobile.slnf     # solution filter excluding the MAUI project
├─ Directory.Build.props    # Nullable, ImplicitUsings, LangVersion=latest (solution-wide)
├─ global.json              # pins .NET SDK 10.0.204
├─ docs/
│  ├─ IMPLEMENTATION_PLAN.md   # architecture + 13-part backlog (source of truth)
│  ├─ STATUS.md                # per-story status board
│  └─ stories/                 # P00–P12 self-contained stories
├─ src/
│  ├─ Annum.Core/            # Entities · Enums · Models · Interfaces · Contracts · Calendar · Services
│  ├─ Annum.Infrastructure/  # Persistence (DbContext, Configurations, Migrations) · Repositories · Auth · Sync · Time
│  ├─ Annum.API/             # Program.cs · Controllers · Contracts (DTOs) · appsettings
│  ├─ Annum.Web/             # Blazor WASM: Pages (tabs) · Services (local store, sync, auth) · wwwroot
│  └─ Annum.Mobile/          # .NET MAUI (Android): Views · ViewModels · Services · Platforms/Android (widgets)
└─ tests/
   └─ Annum.Tests/           # Core · Infrastructure · Auth · Api · Sync · Fakes
```

## Testing

Tests are deterministic: a `FakeDateTimeProvider` supplies a frozen "today", and repository/API tests run against an **isolated SQLite `:memory:`** database (a kept-open connection for relational parity) — never the dev DB. Coverage includes counting edge cases, the calendar-aware breakdown, lunar checkpoints (e.g. Tết 2024 = 2024-02-10, 2025 = 2025-01-29) and round-trips, holidays, the full **encounter matrix** (hand-off, overlap, countdown, hidden, chain, primary ordering), the single-primary constraint, and sync last-write-wins.

```bash
dotnet test Annum.NonMobile.slnf
```

## Documentation & methodology

- [`docs/IMPLEMENTATION_PLAN.md`](docs/IMPLEMENTATION_PLAN.md) — architecture overview and the full 13-part (0–12) backlog; the source of truth.
- [`docs/STATUS.md`](docs/STATUS.md) — the running status board.
- [`docs/stories/`](docs/stories/) — one self-contained story per part (`P00`–`P12`).

The project was built with a **lightweight BMAD** loop — each part becomes a self-contained, context-engineered story implemented one at a time behind a QA gate, keeping the heavyweight ceremony out of a solo greenfield project.
