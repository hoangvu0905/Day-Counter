# Story P04 — Core: Calendar Engine & Encounter/Overlay Logic

- **Status:** Done
- **Part / Epic:** 4
- **Depends on:** P01–P03
- **Owner:** dev agent

## Goal
Build a month grid with lunar dates, holidays, today flag, and per-day counter index overlays per the encounter rules (the crucial feature).

## Context / Dev Notes
- 6×7 grid aligned to `AppSettings.StartOfWeek`.
- **Half-open forward interval `[Target, nextTarget)`** for stop-on-encounter counters → the later counter takes over exactly on its start day.
- Non-stopping counters use `EndBoundary = MaxValue` (coexist). Countdown renders negatives before target, bounded to the grid. Hidden counters contribute no overlays. Overlays ordered primary-first (stable → target-ascending within group).
- Reuses `IDayCountingService.GetIndexForDate`.

## Tasks / Subtasks
- [x] `Services/CalendarService.cs`: grid build, holiday lookup by year(s), `PrepareCounters` (sort + endBoundary), `BuildCell` (lunar/holiday/today/overlays).

## Acceptance Criteria (encounter matrix)
- [x] Stop=true handoff exact at next start (06-13 shows only T2).
- [x] Stop=false overlap: both overlays with own colors/indices in one cell.
- [x] Countdown negatives; no overlay before target when CountDown off.
- [x] Hidden counter → zero overlays.
- [x] Chain T1→T2→T3 disjoint intervals.
- [x] Primary ordered first in shared cell.

## Tests (QA gate)
- `Core/CalendarServiceEncounterTests.cs` (7 tests) asserting exact indices/colors/membership. All green.

## Implementation Prompt (paste to API)
> See Part 4 in IMPLEMENTATION_PLAN.md.

## Change Log / Decisions
- 2026-07-02 — `endBoundary` computed from distinct sorted targets (handles equal-target counters cleanly). Half-open interval is the key correctness invariant (Appendix B #4).
