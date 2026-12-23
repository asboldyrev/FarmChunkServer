# FarmChunkClient 0.6.0 (experimental — native Valheim theme)

Standalone local BepInEx 5 plugin. No mandatory server or other UI mod. Compatible with the published FarmChunkServer 0.4.0 and older stats RPC v1 responses. No world-save changes and no change to the server.

## Install

Remove old FarmChunkClient DLLs. Install the new DLL in BepInEx/plugins, or import the inner local package ZIP in r2modman (Settings > Import local mod). Disable conflicting ZoneScouter overlays. No separate UI-library DLL or font pack is required.

## Features

F2 opens read-only farm statistics (even with F6 disabled). First open discovers a compatible remote server; a compatible server refreshes every 10 seconds while F2 or the large map is open. An unmodded server may log one unknown RPC. Disable Server integration / Enabled to send no requests. F6 toggles zone boundaries, F7 cycles ground/walls/corners, F8 cycles 1x1/3x3/5x5, F9 switches local Compact and ZoneScouter panels. Native temporary map pins are removed when closing the map or disconnecting. No custom prefabs.

Detailed mode shows loaded state, object/owner/instance counts; Compact keeps the object count and creature/item/spawner lists. Sort, show/hide empty sections and fold individual farms using native buttons. Farm names and optional stats require compatible server versions. Taming progress is a subset of wild creatures, grouped by prefab and percentage, not additional population. Server limits and unknown-format fallback remain. Icons use game sprites; if any valid icon exists in a section, all rows reserve its space, otherwise none do. Local ZDO counts are not authoritative server counts. Height uses the game's water level; unknown sea level is shown as a dash.

## Native interface

One original dark warm Valheim-inspired theme. Unity Canvas, uGUI, TextMeshPro, layout groups, nine-sliced generated panel art, native buttons, ScrollRect and a non-interactive HUD. No browser, web assets, copied third-party resources, UI mod dependencies or automatic theme selection. Fonts are selected from game-loaded TMP assets; glyph coverage and typography need runtime verification. Original UI sources and specification: [design-system/valheim-native](../design-system/valheim-native/README.md).

Config: BepInEx/config/local.valheim.farmchunkclient.cfg.

| Setting | Default | Effect |
| --- | --- | --- |
| Interface / Density | Regular | Regular or Compact; changes spacing, not type size |
| Interface / LabelLanguage | Auto | Game language; EN/RU/DE, English fallback |
| Interface / InterfaceScale | 100 | 75–200% relative to 1080p |
| Panel / PanelOpacity | 0 | theme default 94%; explicit values clamp to 80–100% |
| Panel / Style | Compact | Compact or ZoneScouter |
| Server integration / Panel position | Right | Left or Right |
| Server integration / Panel mode | Detailed | Detailed or Compact |

Existing panel positions, world-line color/width, counts, grid, marker, altitude, sort, item localization, icons, pin and hotkey settings remain. Former Hearth Theme and font options are not read. Legacy IMGUI scale and opacity options remain unused. No new theme selector.

## Test in game

- F2 with game cursor visible: collapse, sort, toggle empty sections, scroll with a long list, and test with inventory open and closed. Verify existing EventSystem/input interaction; no new EventSystem is installed.
- Check scale, density, 1280×800 and 1920×1080 (and your native monitor resolution), long farm/item names, Russian and German labels, font coverage and no clipping. Scrollbar should hide when content fits.
- Check F6–F9, all grid sizes, arrow heading and position at all boundaries, sea-relative altitude, nearby objects and game map pins; reconnect and exit to menu.
- Check old/unmodded server responses, statistics refresh, completed/ongoing taming and performance. Build and parser tests alone do not prove in-game rendering or input compatibility.
