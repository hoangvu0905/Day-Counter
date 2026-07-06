# Story P02 — Core: Vietnamese Lunar Calendar + Holidays

- **Status:** Done
- **Part / Epic:** 2
- **Depends on:** P01
- **Owner:** dev agent

## Goal
Deterministic Solar↔Lunar conversion (Vietnam, UTC+7) and a culture-aware holiday provider (solar + lunar-derived).

## Context / Dev Notes
- **Placement decision:** implemented in `Annum.Core` (not Infrastructure) — the algorithm is pure/BCL-only and Blazor WASM reuses it client-side. This overrides the loose "lunar impl in Infra" note in the plan's §0.2 diagram; Part 2's prompt says Core.
- Algorithm: Hồ Ngọc Đức astronomical method (Julian day + new-moon + sun-longitude), `TimeZone = 7.0`.

## Tasks / Subtasks
- [x] `Calendar/VietnameseLunarCalendar.cs` — Jd/new-moon/sun-longitude helpers + `ConvertSolar2Lunar`/`ConvertLunar2Solar`.
- [x] `Calendar/LunarCalendarConverter.cs` — `ILunarCalendarConverter` at UTC+7.
- [x] `Calendar/VietnameseHolidayProvider.cs` — fixed VN + lunar-derived (Tết 1–3, Hùng Kings 10/3, Mid-Autumn 15/8) + minimal en-US set.

## Acceptance Criteria
- [x] Tết 2024 = 2024-02-10, Tết 2025 = 2025-01-29.
- [x] `solar→lunar→solar` round-trip stable across a full year.
- [x] Leap-month detection works (2025 has leap month 6).
- [x] Culture switch changes the holiday set.

## Tests (QA gate)
- `Core/LunarCalendarTests.cs` — Tết checkpoints, solar→lunar, full-year round-trip, leap-month, holiday provider (incl. Mid-Autumn 2024-09-17, Hùng Kings 2024-04-18). All green.

## Implementation Prompt (paste to API)
> See Part 2 in IMPLEMENTATION_PLAN.md.

## Change Log / Decisions
- 2026-07-02 — Ported the amlich algorithm; all lunar checkpoints and round-trip verified.
- 2026-07-02 — Holiday names in Vietnamese for vi-VN; en-US falls back to fixed US federal holidays.
