# Story P00 — Solution & Project Scaffolding

- **Status:** Done            <!-- Draft | Approved | InProgress | Review | Done -->
- **Part / Epic:** 0
- **Depends on:** —
- **Owner:** dev agent

## Goal
Create the `Annum` solution with all six projects, references, and package baselines so every later Part has a home that builds.

## Context / Dev Notes
- **SDK:** .NET 8 pinned via `global.json` → `8.0.422` (`rollForward: latestFeature`). Machine also has SDK 6/7/9/10; the pin keeps the whole solution on .NET 8 per the plan.
- **Solution-wide props:** `Directory.Build.props` sets Nullable, ImplicitUsings, LangVersion=latest for all projects.
- **Layout:** `src/` for product projects, `tests/` for the test project.
- **Reference rule (dependencies point inward):** Infra→Core; API→Core,Infra; Web→Core; Mobile→Core,Infra; Tests→Core,Infra.
- **Environment constraint (important):** only the **.NET 10-band** MAUI/Android workloads are installed (`maui 10.0.20`, `android 36.x`). A `net8.0-android` project cannot build/restore here without the **.NET 8** Android/MAUI workload. Decision deferred to Part 10 (install .NET 8 workload vs. retarget to `net10.0-android`).

## Tasks / Subtasks
- [x] `global.json` (pin SDK 8.0.422) + `Directory.Build.props`.
- [x] `Annum.sln`.
- [x] `Annum.Core` (classlib, net8.0).
- [x] `Annum.Infrastructure` (classlib, net8.0).
- [x] `Annum.API` (`webapi --use-controllers`, net8.0).
- [x] `Annum.Web` (Blazor WASM standalone, net8.0).
- [x] `Annum.Tests` (xUnit, net8.0).
- [x] `Annum.Mobile` (net8.0-android MAUI placeholder csproj + refs; full app in Part 10/11).
- [x] Wire all project references per the rule above.
- [x] `.gitignore` + `.editorconfig` (via `dotnet new`).
- [x] `Annum.NonMobile.slnf` solution filter (excludes Mobile until workloads are set up).

## Acceptance Criteria (= this story's Definition of Done)
- [x] `dotnet build Annum.NonMobile.slnf` succeeds — **0 warnings, 0 errors** across the 5 non-mobile projects.
- [x] `dotnet test` runs without error (1 placeholder test passing).
- [x] Reference graph matches the plan.
- [x] `Annum.Mobile` exists in the solution as a `net8.0-android` project (build activated in Part 10).

## Tests (QA gate)
- Placeholder xUnit test (`UnitTest1`) passes. Real coverage begins in P01/P12.

## Implementation Prompt (paste to API)
> Scaffold a .NET 8 solution named `Annum` using Clean Architecture (see Part 0 in IMPLEMENTATION_PLAN.md). Projects under `src/` and `tests/`; reference graph Infra→Core, API→Core,Infra, Web→Core, Mobile→Core,Infra, Tests→Core,Infra; `Directory.Build.props` (Nullable/ImplicitUsings/LangVersion) and `global.json` pinning SDK 8; standard `.gitignore`/`.editorconfig`. Do not add domain code yet.

## Change Log / Decisions
- 2026-07-02 — Scaffolded all six projects; build + test green on the 5 non-mobile projects.
- 2026-07-02 — **Decision:** pinned SDK to .NET 8 (`global.json`). Machine lacks .NET 8 MAUI/Android workloads (only .NET 10-band present), so `Annum.Mobile` (net8.0-android) is a non-building placeholder for now and is excluded from builds via `Annum.NonMobile.slnf`. Workload vs. retarget decision to be made in Part 10.
- 2026-07-02 — Used `dotnet new webapi --use-controllers` so Part 7 can build on a controller-based API.
