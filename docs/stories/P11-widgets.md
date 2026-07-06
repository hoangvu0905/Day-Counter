# Story P11 — Android Native Widgets (1x1, 2x1, large A/B/C)

- **Status:** Done (code complete; Android build/run to be done by the user)
- **Part / Epic:** 11
- **Depends on:** P10
- **Owner:** dev agent

## Goal
Home-screen widgets in C# via Android bindings that refresh at date change.

## Context / Dev Notes
- **Data path:** the app writes a JSON counter snapshot to `FilesDir/annum_widget.json` (`WidgetSnapshotStore`) whenever data changes; widgets read it and compute the count with Core's `DayCountingService` (pure — no DI container needed in widget context). Per-widget config (counter id + template) in SharedPreferences (`WidgetConfigStore`).
- **Providers** (`AppWidgetProvider` + `RemoteViews`, registered via `[BroadcastReceiver]`/`[MetaData]` attributes → manifest auto-generated):
  - `Widget1x1Provider` — day-count number colored by ColorHex.
  - `Widget2x1Provider` — title + day-count.
  - `WidgetLargeProvider` — Template **A** (primary + next 3), **B** (primary + target date), **C** (two counters side-by-side); template chosen per widget.
- **Config activity** `WidgetConfigActivity` (`ACTION_APPWIDGET_CONFIGURE`) — pick a counter or fall back to primary; sets `Result.Ok` with the widget id.
- **`DateChangeReceiver`** — `ACTION_DATE_CHANGED` (fires at midnight) + TIME/TIMEZONE/BOOT → `WidgetUpdater.UpdateAll()` re-broadcasts to every provider.
- Layouts under `Platforms/Android/Resources/layout/`; `appwidget-provider` metadata under `Resources/xml/`; manifest adds `RECEIVE_BOOT_COMPLETED` + cleartext (dev).

## Tasks / Subtasks
- [x] `WidgetStorage` (snapshot + per-widget config), `WidgetSupport` (`WidgetRenderer` + `WidgetUpdater`).
- [x] `Widget1x1Provider`, `Widget2x1Provider`, `WidgetLargeProvider` (A/B/C).
- [x] `WidgetConfigActivity`, `DateChangeReceiver`.
- [x] Layouts (`widget_1x1/2x1/large_a/large_b/large_c/config`) + provider metadata xml.
- [x] Manifest permissions.

## Acceptance Criteria
- [ ] *(User)* Each size installs; config picks/creates a counter; number recolors by ColorHex; updates after a simulated date change.

## Tests (QA gate)
- Not unit-testable (Android UI surface). The count math is Core (`DayCountingService`) and covered by the 75 backend tests.

## Change Log / Decisions
- 2026-07-02 — Widgets read a JSON snapshot rather than EF directly (widgets can run without the app's DI). `WidgetSnapshotStore` is refreshed by `CounterDataService` (CRUD) and `MobileSyncService` (after sync).
- 2026-07-02 — Refresh relies on `ACTION_DATE_CHANGED` (system midnight broadcast) instead of an explicit AlarmManager; documented as sufficient for a day counter (AlarmManager remains a possible enhancement).
- 2026-07-02 — **Known gap vs plan:** the config activity selects an existing counter (or primary); "create a new counter from the widget (defaulting IsHiddenFromCalendar=true)" is not yet implemented (would need DB write from the activity). Noted for follow-up.
