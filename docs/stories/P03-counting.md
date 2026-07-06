# Story P03 — Core: Day-Counting & Date-Breakdown Services

- **Status:** Done
- **Part / Epic:** 3
- **Depends on:** P01, P02
- **Owner:** dev agent

## Goal
The numbers behind the Total Days and Date Breakdown tabs and the widgets.

## Context / Dev Notes
- Injects `IDateTimeProvider` (no `DateTime.Now`).
- Counting semantics: forward = `dayDelta + (IncludeCurrentDay ? 1 : 0)`; backward = raw negative `dayDelta` (rendered only when `CountDown`, decided in Part 4).

## Tasks / Subtasks
- [x] `Services/DayCountingService.cs`: `GetIndexForDate`, `GetCountForToday` (Passed/Remaining/Today + text), `GetBreakdown`.
- [x] Breakdown uses an iterative peel (AddYears/AddMonths clamp) — robust for leap years / month lengths, avoids manual-borrow bugs.

## Acceptance Criteria
- [x] IncludeCurrentDay flips target-day index 1↔0; forward increments; countdown −1 the day before.
- [x] "500 days passed" / "45 days left" / singular "1 day …" / "Today".
- [x] Breakdown: plan example 1y4m15d; leap-Feb borrow → (0,1,1); leap-day anniversary → 1 year; same-date → "0 days".

## Tests (QA gate)
- `Core/DayCountingServiceTests.cs` (14 tests) + `Fakes/FakeDateTimeProvider.cs`. All green.

## Implementation Prompt (paste to API)
> See Part 3 in IMPLEMENTATION_PLAN.md.

## Change Log / Decisions
- 2026-07-02 — Chose iterative AddYears/AddMonths breakdown over manual day-borrow (the naive borrow leaves days negative for Jan-31→Mar-1). Verified against the plan's edge cases.
