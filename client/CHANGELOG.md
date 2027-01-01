# Changelog

## 0.8.0 — production monitoring

- Always use the shared mod arrow in the chunk HUD; remove the redundant vanilla marker option, retaining marker size and camera direction.
- Show production for FARM sectors, grouped by prefab and status, with optional detailed quantities and progress ranges.
- Localize production status and use vanilla piece names/icons when available.
- Preserve the existing optional protocol and previous server compatibility. The author reported successful in-game testing of the update and the final HUD arrow adjustment.

## 0.7.4 — public shared UI update

- Require ValheimModCore 0.2.1 and use its shared panel, button, icon-button and layout APIs.
- Use the shared progress control for server-reported taming groups; show the group count separately and percentage once.
- Update progress bars in place when only progress changes and the displayed group layout stays the same. Rebuild safely for changes to groups or other statistics.
- Refine spacing in farm statistics and the sector HUD, retaining shared opacity, density, scale and saved preferences.
- Preserve the existing optional server protocol, map pin integration and plugin GUID. No server update needed.
- Author confirmed the client UI and displayed taming progress in game, including the server's `[TAME]` mode.

## 0.7.3 — first public client release

- Standalone chunk boundary overlay: Ground, Walls and Corners, with 1 × 1, 3 × 3 and 5 × 5 grids.
- Compact chunk compass and altitude HUD; independent visibility and configurable shortcut.
- Optional read-only farm statistics, temporary map markers, farm names and saved taming progress from compatible servers.
- Shared native UI and live settings through ValheimModCore 0.1.2.
- Remappable shortcuts, per-panel scaling, EN/RU/DE interface localization.
- Sorting remains on the statistics panel; detail level and empty sections are controlled in settings.
- Avoid rebuilding the statistics view for unchanged decoded replies; calculate overflow before showing the scrollbar and preserve scroll position.
- Previous experimental layouts and legacy F6–F9 bindings are retired.

No server protocol or farm simulation changes. First public client package; earlier versions were experimental development builds.

