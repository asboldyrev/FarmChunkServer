# FarmChunkClient 0.5.0 (experimental — Hearth UI)
Standalone local BepInEx 5 plugin. No required server plugin or custom prefabs; optional stats RPC, no changes to world saves.
Install FarmChunkClient.dll into the local game's BepInEx/plugins/FarmChunkClient directory. Disable ZoneScouter before testing.
F6 toggles overlay (off at startup), F7 cycles terrain lines / wall outlines / corner posts, F8 cycles 1x1 / 3x3 / 5x5. Current zone edges brighter. Coordinates and distances to edges shown on screen. Settings in BepInEx/config/local.valheim.farmchunkclient.cfg.
Uses ZoneSystem coordinates and terrain height queries. Missing terrain samples are skipped rather than drawn at incorrect heights. Visuals are pooled and refreshed once per second or when moving between zones. No colliders.
Wall mode draws outlines, not filled transparent walls. No minimap or F2 integration yet. Build success does not establish runtime compatibility; test on the current client.

## Panels (0.1.2)
F9 switches Compact / ZoneScouter. Both are top-centred. Compact shows north-up sector diagram, player facing and distances to edges. ZoneScouter shows X/Y/Z, sector and locally known ZDO counts with a 1x1, 3x3 or 5x5 grid matching F8. X increases down rows, Z across columns as in the supplied reference. Counts are refreshed once per second only when enabled in ZoneScouter style; they are client-side counts, not authoritative server totals. A zero is zero known objects, not proof the sector is empty. A dash means counts unavailable. Panel settings: Style, Scale, Background opacity, Top offset, Show sector grid, Show ZDO counts, Highlight nearest edge, Show display mode. Existing Display/Show coordinates controls panel visibility. No server changes, no RPCs.

## Player marker fix (0.1.2)
Compact panel draws a texture arrow using the panel-local transform. It attempts to reuse the game's Minimap player sprite, with a generated yellow arrow fallback. Player marker size (20) and Use vanilla player marker (true) are in Panel settings. No game assets are bundled. Actual sprite compatibility and heading require in-game testing.

## Compact panel (0.1.3)
Camera-facing arrow; map on the left and Sector, Height, Grid type and Grid size cards on the right. Height is player Y minus the game ZoneSystem water level (not waves or terrain). If the sea-level field is unavailable, the relative height shows a dash instead of an assumed value. Panel / Show Y coordinate and Show height decimal are independent booleans, both true by default. Precision applies to the Height card and its Y value only. Existing ZoneScouter mode and hotkeys remain unchanged.

## Optional server panel (0.2.0)
F2 toggles the read-only stats panel alongside the vanilla panel, even if local F6 overlay is off. First opening attempts one discovery on a remote server; no reply means no repeat requests until reconnect. Compatible servers refresh while the panel is open, once every 10 seconds. An unmodded server may log one unknown RPC on discovery. Client integration / Enabled=false prevents all discovery and stats requests. Local tools (including single player) do not depend on server support. Panel / Card background opacity=1 makes the map cards opaque independently of the overall backdrop. The server panel is a separate overlay, not a patch of vanilla F2. Runtime compatibility still requires testing.

## Structured F2 panel (0.2.1)
Compatible with unchanged FarmChunkServer 0.2.0 (protocol v1). The client decodes the existing text snapshot into a summary and separate, opaque farm cards. Unknown formats remain readable in a raw text fallback. In [Server integration]: Panel mode = Detailed, Show empty sections = true, Sort ground items by count = true. Compact omits ownership/instantiation and loaded fields but keeps creature/spawner/item rows. Empty sections can be hidden; sorting false means alphabetical. The three panel buttons persist these settings if the game cursor is available. The server still returns only its top 12 creature / 16 item types, with a count of omitted types; client sorting never implies the omitted data is available. F6–F9 and standalone mode are unchanged. Only the client DLL needs updating.

## 0.3.0
Both creature and item lists share the sort control (count descending or displayed name). Game-language names and available icons (item icons, creature trophy icons) are optional. Missing assets fall back to text. Fold each farm with +/−; folds retained during the connection. Panel position Left/Right and horizontal/vertical offsets. Optional temporary large-map centre pins; no saved or shared pins, removed when map closes or connection ends. Opening F2 or the map can discover the server; no repeated discovery without a response. Farm names require server 0.3.0; older 0.2.0 remains usable. Local package import in r2modman: first remove the manually installed FarmChunkClient.dll to avoid duplicates, then Settings > Import local mod and select the inner package ZIP. No Thunderstore publication required.

## 0.3.1
F2 list alignment: each creature/item section reserves the same icon column for all rows only if at least one drawable icon is present and icons are enabled. Otherwise all rows use the ordinary left padding. Server 0.3.0 and all existing settings remain compatible.

## 0.4.0
F2 shows a TAMING PROGRESS (WILD SUBSET) section for animals with saved vanilla taming progress, grouped by prefab and whole percentage, with quantities where several animals have the same progress. It uses the same localized names, icons and conditional icon column as the other sections. The existing wild count includes these animals; the progress section is a breakdown, not an additional population. Percent is rounded down; 100% is represented by the creature moving into the tamed category. Missing optional data on older servers is not zero progress. The server sends at most 16 groups per sector and the remaining animal count. Actual progress can pause for vanilla reasons; the client does not modify it. Server 0.4.0 is required for this new data; all existing local tools and older stats remain usable.

## 0.5.0 — Native Hearth UI 1.0.12

The client-only branch preserves all existing farm statistics and the server's 0.4.0 RPC protocol. No server update is required. F2, F6, F7, F8 and F9 retain their functions. Map pins remain native temporary Valheim pins. Both local sector-panel styles and the F2 statistics window use native Unity IMGUI components, semantic colors, framed windows, value tiles, list rows, conditional icon columns, expandable cards and progress bars. The 3D terrain lines retain their user-configured color and existing world-space geometry.

Settings in `local.valheim.farmchunkclient.cfg`:

| Section / key | Default | Effect |
| --- | --- | --- |
| Interface / Theme | Day | Day or Night |
| Interface / Density | Regular | Regular or Compact (spacing, not type size) |
| Interface / LabelLanguage | Auto | Game language; English, Russian, German; English fallback |
| Interface / InterfaceScale | 100 | 75–200 percent for both panels, with fitting/scrolling on small screens |
| Panel / PanelOpacity | 0 | theme default, Day 94%, Night 92%; explicit values clamp at Day 94% / Night 50% |
| Interface / VanillaBlendFont | false | Optional Averia Serif Libre preference instead of the display/body roles |

Old Panel / Scale, Background opacity and Card background opacity keys no longer control rendering; the new shared settings take precedence. Existing position, display, item-name localization, icon, sorting, empty-section, map and hotkey settings remain.

The three font roles are Forum, Spectral and PT Sans. A platform-specific native Unity font AssetBundle (`hearth-fonts-linux`, `hearth-fonts-windows`, or `hearth-fonts-macos`) or the generic `hearth-fonts` beside the DLL is supported. See [native-fonts/README.md](native-fonts/README.md) for the build-time conversion pipeline with licensed native font assets. Without it, the client tries installed OS fonts and uses the Unity/game GUI font as a fallback; the current package does **not** contain a font bundle. Exact font parity and CJK glyph fallback are therefore not guaranteed. No web technologies or remote font requests are used at runtime.

The F2 panel accepts Tab / Shift+Tab and Enter / Space when the game cursor is visible. Pointer controls continue to work; actual controller integration needs testing. Long text in F2 is truncated with native tooltips; status text wraps. The density setting is independent of Detailed/Compact statistics content mode and the Compact/ZoneScouter local panel layouts.

Design source and native token projection: [../design-system/hearth-ui/README.md](../design-system/hearth-ui/README.md). The original designer archive still needs to be imported unchanged via the supplied verified importer. The web demo is a reference only and must not enter the runtime package.

### Native acceptance checklist

- Check both themes and densities in F2 and both zone panels, including bright snow, dark caves and 1280×800 / 1920×1080.
- Check scale 75, 100, 125, 150 and 200, panel opacity overrides, long farm names and item names, RU/DE/EN and game-language auto selection.
- Verify progress groups and old-server fallback; no hidden rows or clipped numeric values, no double-counting wild subsets, mixed/missing icons aligned.
- Check pointer, scroll, Tab, Enter, collapse, settings toggles, all F6–F9 modes, map pins and reconnecting; check conflicts with game UI and controller.
- Confirm actual native font assets and glyph coverage. The web screenshots/contrast audit are not evidence of in-game visual acceptance.
