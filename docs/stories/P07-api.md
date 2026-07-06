# Story P07 — API: Controllers, DTOs, DI, Swagger, JWT middleware

- **Status:** Done
- **Part / Epic:** 7
- **Depends on:** P05, P06
- **Owner:** dev agent

## Goal
The backend server the Web/Mobile clients call: authenticated CRUD + settings, JWT bearer, Swagger.

## Context / Dev Notes
- `Program.cs`: `AddAnnumInfrastructure(UseSqlite)`, `AddAnnumAuth`, JwtBearer (`MapInboundClaims=false` to keep raw `sub`), CORS policy from `Cors:AllowedOrigins`, Swagger with Bearer security, `AddProblemDetails` + `UseExceptionHandler`, `Database.Migrate()` on startup. `public partial class Program;` exposed for tests.
- DTOs in `Contracts/` (Auth, DayCounter, AppSettings) + manual `Mapping`.
- `CountersController` [Authorize], user-scoped via `ClaimsPrincipal.GetUserId()` (sub). First counter auto-primary; single-primary preserved by **demoting other primaries in a separate SaveChanges first** (SQLite checks the filtered unique index immediately, so a one-shot save would transiently have two primaries).
- Validation: non-empty Title, `ColorHex.IsValid`.

## Tasks / Subtasks
- [x] `Contracts/` DTOs + `Mapping.cs`; `Extensions/ClaimsPrincipalExtensions.cs`.
- [x] `AuthController`, `CountersController` (CRUD), `SettingsController`.
- [x] `Program.cs` wiring; `appsettings.json` (Jwt/Auth/ConnectionStrings/Cors).
- [x] Package: Microsoft.AspNetCore.Authentication.JwtBearer 8.0.10; removed WeatherForecast template.

## Acceptance Criteria
- [x] `[Authorize]` endpoints reject anonymous (401).
- [x] First counter created is `IsPrimary=true`; a second is not.
- [x] Promoting a counter to primary clears the previous primary.
- [x] Swagger exposes the endpoints with Bearer auth.

## Tests (QA gate)
- `Api/ApiFactory.cs` (WebApplicationFactory + isolated `:memory:` SQLite + stub verifier) and `Api/CountersApiTests.cs` (401, first-primary, single-primary toggle). All green.

## Change Log / Decisions
- 2026-07-02 — **Bug found & fixed in tests:** Program read the JWT key eagerly (variable) but JwtTokenService reads it lazily (IOptions); a WebApplicationFactory config override lands between the two reads → sign/validate key mismatch (401). Fix: test factory uses the app's own appsettings key for both. (If prod ever needs per-test keys, make Program read the key lazily too.)
- 2026-07-02 — Single-primary toggle uses a two-phase save (demote others, then set) to avoid transient unique-index violation in SQLite.
- 2026-07-02 — Dev JWT key lives in appsettings.json with a "change me in production" note; real key via env/user-secrets.
