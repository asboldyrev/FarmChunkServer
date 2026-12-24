# FarmChunkClient 0.7.3 (experimental — ValheimModCore)

Client-only mod; requires ValheimModCore 0.1.2 and BepInEx. FarmChunkServer 0.4.0 does not change and requires no Core. Optional stats RPC v1 and temporary map pins preserved; local tools work without a modded server.

## Install local test build

Remove old FarmChunkClient DLLs. Install both DLLs from the combined local test artifact, under separate folders in BepInEx/plugins. The Thunderstore-formatted client manifest declares Core as a dependency; until Core is published, manual install is the reliable way to test both together. Do not mix earlier client builds or duplicate Core DLLs.

## Settings

Escape → Mod settings (Core's separate pause-screen button) → General or FarmChunk. General scale defaults to 80%, density, language and opacity apply immediately. FarmChunk sections include display, hotkeys, HUD and farm statistics. All registered values persist in their respective BepInEx configs. Individual HUD and stats scale multiply the Core scale. Technical entries (e.g. line color) remain in config.

Boundaries and compass HUD are independent; defaults boundaries off, HUD on. Choose ground/walls/corners and 1x1/3x3/5x5 from the menu. F6–F9 old bindings no longer execute. Optional boundaries and compass shortcuts are unassigned by default. F2 statistics remains remappable/clearable (F2 also opens vanilla diagnostics). Toggle statistics via the menu even without a shortcut; close via the window × or its registered shortcut. Escape opens pause menu without forcibly closing the farm panel for live adjustment.

ZoneScouter (global XYZ and ZDO grid) is removed. Compass retains sector, distance to edges, camera marker, altitude relative to sea level and optional grid settings/Y. No scanning of ZDOs for old grid. Existing F2 lists, folding, taming percentages, conditional icons, sorting, read-only RPC, map pins and localization remain.

Core is now the sole source of UI and theme; no copied design system in this project. Build with sibling ValheimModCore checkout or -p:CoreRoot=/absolute/path; CI pins the exact Core commit a6dde6456e4517f2b9c47b2a8f6799f78fe9fe92. Shared library is a separate DLL, not bundled in the normal client package.

Runtime checks needed: Escape menu visibility, mouse interaction, live scale/density, independent HUD and boundaries, no F6–F9 conflicts, F2 and close button, custom hotkeys, reconnect and server stats. F2 uses the shared high-priority window layer, below the modal settings menu; the Core modal suspends its raycaster for live previews. Verify actual stacking against vanilla and installed UI mods in game. No runtime game test in CI.

## 0.7.1
Use Core 0.1.1's centered button layout, synchronous Canvas scaling and shared foreground/modal ordering. The HUD is non-interactive as before; farm statistics stay visible but cannot receive pointer input while the Core settings window is open. No server, statistics protocol, key binding or farm simulation changes.

## 0.7.2
Use Core 0.1.2's fixed-height buttons and shared Metric component. Active/limit, waiting, and player counts are still read from the same parsed server snapshot; only their rendering changed. Close/fold buttons stay square; long farm titles can wrap without stretching the button. Server remains unchanged. Verify layout and value visibility in game.

## 0.7.3
Detail level and empty sections are controlled only in the common settings menu. Sorting remains on the statistics panel and retains its persisted configuration value. Register a separate optional compass shortcut in FarmChunk / Hotkeys (unassigned by default); it toggles the same HUD setting as the menu and does not change boundary visibility. Identical decoded statistics responses now retain snapshot identity; the freshness timer still resets. For actual content changes, fit the window before enabling the scrollbar, and reserve its width only when the content overflows. Preserve scroll position when overflowing. No Core or server code changes. Runtime verification: repeated refreshes with short and long farm lists, changed counts, farm names and taming progress, sorting, fold/unfold, and HUD shortcut independence.
