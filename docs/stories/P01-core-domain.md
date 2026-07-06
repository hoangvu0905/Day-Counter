# Story P01 — Core: Entities, Enums, Value Objects, Interfaces

- **Status:** Done            <!-- Draft | Approved | InProgress | Review | Done -->
- **Part / Epic:** 1
- **Depends on:** P00
- **Owner:** dev agent

## Goal
Establish the domain vocabulary the whole system speaks — entities, enums, value objects, and the abstractions (interfaces) that later Parts implement — with `Annum.Core` dependency-free (BCL only).

## Context / Dev Notes
- **Invariants seeded here (Appendix B):** client-generated `Guid` keys on `User`/`DayCounterItem`; sync metadata (`LastModifiedUtc`, `SyncStatus`) on `DayCounterItem`; `IsPrimary` single-primary flag; time abstracted via `IDateTimeProvider` (no `DateTime.Now` in Core).
- **Dates:** entities store `DateTime` (UTC); counting/calendar value objects use `DateOnly`.
- **Namespaces:** `Annum.Core.Enums`, `.Entities`, `.Models`, `.Interfaces`, `.Common`.
- **Forward refs handled:** service-contract interfaces defined now (`IDayCountingService`, `ICalendarService`, `ISyncService`, `IAuthService`, `ITokenService`, `IPasswordHasher`); their result types (`AuthResult`, `SyncResult`) added to `Core.Models`. Part 8 will add the sync **DTOs** in `Core.Contracts`; `ISyncService` may be refined then.

## Tasks / Subtasks
- [x] Enums: `AuthProvider`, `SyncStatus`, `CountDirection` (`Enums/Enums.cs`).
- [x] Entities: `User`, `DayCounterItem` (+ sync metadata), `AppSettings`.
- [x] Value objects: `DateBreakdown` (custom `ToString`), `CountResult`, `CounterOverlay`, `LunarDate`, `Holiday`, `CalendarDayCell`, `CalendarMonth`, `AuthResult`, `SyncResult`.
- [x] Interfaces: `IDateTimeProvider`; repositories + `IUnitOfWork`; `ILunarCalendarConverter`, `IHolidayProvider`; domain services; auth abstractions.
- [x] `Common/ColorHex` validation helper (`[GeneratedRegex]`, `IsValid`, `Normalize`).
- [x] Remove template `Class1.cs`.

## Acceptance Criteria (= this story's Definition of Done)
- [x] `Annum.Core` compiles with no dependencies beyond the BCL.
- [x] `DateBreakdown.ToString()` handles singular/plural, skips zero parts, and renders "0 days" when all-zero.
- [x] `ColorHex.IsValid`/`Normalize` accept `#RRGGBB` and reject malformed input.
- [x] Solution build + tests remain green.

## Tests (QA gate)
- `Core/DateBreakdownTests.cs` — zero-days, pluralization, zero-part skipping.
- `Core/ColorHexTests.cs` — valid/invalid patterns, normalize + throw.
- Added **FluentAssertions 6.12.0** (Apache-licensed 6.x line; 8.x is commercial) to `Annum.Tests`.
- Result: **18 passing**, build 0/0.

## Implementation Prompt (paste to API)
> In `Annum.Core`, create the domain model per Part 1 of IMPLEMENTATION_PLAN.md: the enums, entities (with sync metadata on `DayCounterItem`), value objects, interfaces (time, repositories, unit of work, calendar abstractions, domain services, auth), and a `ColorHex` helper. Keep Core dependency-free, Nullable enabled, English comments. Implement `DateBreakdown.ToString()` with correct singular/plural and "0 days" for the all-zero case.

## Change Log / Decisions
- 2026-07-02 — Implemented all Part 1 types; Core builds 0/0; 18 unit tests green.
- 2026-07-02 — **Decision:** grouped small value objects into themed files (`CountingModels`, `CalendarModels`, `ServiceResults`) and interfaces by concern rather than one-type-per-file, to keep the change reviewable.
- 2026-07-02 — **Decision:** added `AuthResult`/`SyncResult` to `Core.Models` so the auth/sync service interfaces compile now; `IDayCounterRepository` gained a convenience `GetPrimaryAsync` for the Total Days tab.
- 2026-07-02 — **Decision:** pinned FluentAssertions to 6.12.0 to stay on the free (Apache 2.0) line; v8+ requires a commercial license.
- 2026-07-02 — Default `DayCounterItem.ColorHex` = `#2196F3` (overridden by UI on create).
