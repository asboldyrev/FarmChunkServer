# FarmChunkClient

A client-side chunk visualization and farm monitoring companion for Valheim. See zone boundaries, locate yourself inside a chunk, and optionally view live farm statistics from [FarmChunkServer](https://thunderstore.io/c/valheim/p/asboldyrev/FarmChunkServer/).

Powered by [ValheimModCore](https://thunderstore.io/c/valheim/p/asboldyrev/ValheimModCore/) for native UI, in-game settings and configurable hotkeys.

**FarmChunkServer is optional.** The chunk HUD and world-space boundaries work without a modded server. Farm statistics and farm map pins require a compatible FarmChunkServer installation with statistics sharing enabled. The client does not load chunks, simulate farms or change server gameplay.

Version 0.7.4 has been tested in-game by the author, including the shared UI, farm statistics, and the server's `[TAME]` mode. Screenshots below show the previous client release; the new shared component styling is similar.

Version 0.8.0 is experimental and needs in-game validation.

## Farm statistics

![Farm statistics panel in game](https://raw.githubusercontent.com/asboldyrev/FarmChunkServer/596cdfaa9ecc941ac0ec00deae0a4892fa97ab81/client/docs/screenshots/01-farm-statistics.webp)

- Active zones, configured limit, waiting zones and online player count.
- Named farms, modes, sector coordinates, loaded state and object counts.
- Creature counts, ground item stack quantities and supported spawner presence.
- Saved taming progress bars from ValheimModCore, grouped by creature and percentage with group counts, when reported by the server. Progress-only updates reuse existing bars when the group layout is unchanged.
- Production section for FARM sectors from FarmChunkServer 0.5.0: building names/icons, counts by status, input, fuel, stored/ready units and progress when available. Detailed mode shows quantities; Compact shows states and building counts. Unknown or unloaded states are explicit.
- Collapsible farm cards, sorting by count or name, optional game-language names and icons.
- Optional temporary farm markers on the world map.
- Automatic refresh approximately every 10 seconds while statistics or the large map is open. Identical replies update the freshness timer without recreating the panel.

Statistics are read-only snapshots, not a guarantee of current production, active taming ticks or spawning. The server administrator controls whether they are shared with players.

## Chunk boundaries and compass HUD

Valheim world zones measure 64 × 64 metres. The overlay displays the current sector or a surrounding 3 × 3 / 5 × 5 grid. The compact HUD shows the sector, position and heading inside it, distances to its four edges, sea-relative altitude and optional grid settings.

### Walls

![Walls mode with a 3 × 3 grid](https://raw.githubusercontent.com/asboldyrev/FarmChunkServer/596cdfaa9ecc941ac0ec00deae0a4892fa97ab81/client/docs/screenshots/02-walls-3x3.webp)

### Corners

![Corner markers in the current sector](https://raw.githubusercontent.com/asboldyrev/FarmChunkServer/596cdfaa9ecc941ac0ec00deae0a4892fa97ab81/client/docs/screenshots/03-corners-1x1.webp)

### Ground

![Ground boundary in the current sector](https://raw.githubusercontent.com/asboldyrev/FarmChunkServer/596cdfaa9ecc941ac0ec00deae0a4892fa97ab81/client/docs/screenshots/04-ground-1x1.webp)

The chunk HUD always uses the shared mod arrow, with configurable size and camera-heading rotation. The boundary overlay and compass HUD can be enabled independently. Wall height, line width and grid size are configurable.

## Installation

Install FarmChunkClient with r2modman or Thunderstore Mod Manager. Required client dependencies:

- BepInExPack_Valheim 5.4.2360 or compatible.
- ValheimModCore 0.2.1 or compatible.

For a manual installation, place FarmChunkClient.dll in BepInEx/plugins and install both dependencies separately. Remove older copies of the client DLL before upgrading. No server installation of FarmChunkClient or ValheimModCore is required.

For remote statistics, the dedicated server must run a compatible [FarmChunkServer](https://thunderstore.io/c/valheim/p/asboldyrev/FarmChunkServer/) version (0.4.0 or a compatible later version for taming progress). Production requires FarmChunkServer 0.5.0. Earlier v1 responses may provide fewer fields.

## In-game settings

Open Escape → Mod settings → FarmChunk. Change settings without restarting the game. Preferences are saved in BepInEx configuration files.

![Chunk display and boundary settings](https://raw.githubusercontent.com/asboldyrev/FarmChunkServer/596cdfaa9ecc941ac0ec00deae0a4892fa97ab81/client/docs/screenshots/05-chunk-settings.webp)

![Farm statistics settings](https://raw.githubusercontent.com/asboldyrev/FarmChunkServer/596cdfaa9ecc941ac0ec00deae0a4892fa97ab81/client/docs/screenshots/06-farm-settings.webp)

| Action | Default shortcut |
| --- | --- |
| Toggle farm statistics | F2 |
| Toggle world boundaries | Unassigned |
| Toggle chunk compass HUD | Unassigned |

F2 also opens Valheim's own diagnostics. You can reassign or clear any of these shortcuts in the Hotkeys section. The statistics window can also be toggled from the settings menu. Core checks shortcut conflicts among registered mods, not all third-party bindings.

Use the General section to change shared interface scale, density, opacity and language. FarmChunk provides per-panel scale and position, compass options, statistics detail, icons and empty-section visibility. Sorting is controlled directly on the statistics panel. The UI supports English, Russian and German; game-language item names are optional.

## Compatibility and support

Client-only BepInEx 5 plugin. No custom prefabs, additional game assets or mandatory server mod. The client does not modify world saves or farm simulation. Statistics are unavailable if the server does not support or allow the RPC. The author confirmed the 0.7.4 client interface and taming progress in game. Compatibility with every game version and third-party UI mod is not guaranteed.

Source and issues: [GitHub](https://github.com/asboldyrev/FarmChunkServer/tree/experimental/farm-production-0.5.0) · [Report an issue](https://github.com/asboldyrev/FarmChunkServer/issues).

MIT license. See LICENSE and THIRD-PARTY-NOTICES.md. Native UI is supplied by ValheimModCore; no copied third-party UI assets are included.

