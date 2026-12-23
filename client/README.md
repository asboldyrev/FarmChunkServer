# FarmChunkClient 0.7.0 (experimental — ValheimModCore)

Client-only mod; requires ValheimModCore 0.1.0 and BepInEx. FarmChunkServer 0.4.0 does not change and requires no Core. Optional stats RPC v1 and temporary map pins preserved; local tools work without a modded server.

## Install local test build

Remove old FarmChunkClient DLLs. Install both DLLs from the combined local test artifact, under separate folders in BepInEx/plugins. The Thunderstore-formatted client manifest declares Core as a dependency; until Core is published, manual install is the reliable way to test both together. Do not mix earlier client builds or duplicate Core DLLs.

## Settings

Escape → Mod settings (Core's separate pause-screen button) → General or FarmChunk. General scale defaults to 80%, density, language and opacity apply immediately. FarmChunk sections include display, hotkeys, HUD and farm statistics. All registered values persist in their respective BepInEx configs. Individual HUD and stats scale multiply the Core scale. Technical entries (e.g. line color) remain in config.

Boundaries and compass HUD are independent; defaults boundaries off, HUD on. Choose ground/walls/corners and 1x1/3x3/5x5 from the menu. F6–F9 old bindings no longer execute. New optional boundaries shortcut is unassigned by default. F2 statistics remains remappable/clearable (F2 also opens vanilla diagnostics). Toggle statistics via the menu even without a shortcut; close via the window × or its registered shortcut. Escape opens pause menu without forcibly closing the farm panel for live adjustment.

ZoneScouter (global XYZ and ZDO grid) is removed. Compass retains sector, distance to edges, camera marker, altitude relative to sea level and optional grid settings/Y. No scanning of ZDOs for old grid. Existing F2 lists, folding, taming percentages, conditional icons, sorting, read-only RPC, map pins and localization remain.

Core is now the sole source of UI and theme; no copied design system in this project. Build with sibling ValheimModCore checkout or -p:CoreRoot=/absolute/path; CI pins the exact Core commit fe699060a5e4c9f6315a617352b42f10475e77f5. Shared library is a separate DLL, not bundled in the normal client package.

Runtime checks needed: Escape menu visibility, mouse interaction, live scale/density, independent HUD and boundaries, no F6–F9 conflicts, F2 and close button, custom hotkeys, reconnect and server stats. Existing F2/minimap stacking issue not addressed yet. No runtime game test in CI.
