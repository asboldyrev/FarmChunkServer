# FarmChunkServer

Keep selected farm sectors active on a **dedicated Valheim server**, even when players are far away. Manage farms with ordinary wooden signs — no new items, no custom prefabs and no required client plugin.

**Version 0.5.0 (experimental).** Adds a combined taming/breeding sign and read-only production statistics. The author reported successful in-game testing of the update with FarmChunkClient 0.8.0. Production, breeding, taming and selected spawners were also tested in earlier server builds. Back up your world before use. Do not rely on unattended farms until you have tested them in your own world.

## Features

| Sign | Purpose |
| --- | --- |
| `[FARM]` | Keep supported production objects running, e.g. smelters, fermenters, beehives and cooking stations. |
| `[BREED]` | Continue simulation of fully tamed animals and their breeding. |
| `[TAME]` | Continue taming animals that have already started vanilla taming. |
| `[TAME+BREED]` | Both animal modes with one sign; each creature transitions independently after taming. |
| `[SPAWNER]` | Run nearby greydwarf nests and surtling geysers, within their original activation range. |

- A sign selects its own 64 × 64 m sector.
- Multiple modes can share one sector, using multiple signs.
- Optional names: `[BREED] Boars`, `[TAME+BREED] Asksvin`, `[FARM] Workshop`. The reversed spelling `[BREED+TAME]` is also accepted.
- Ordinary ambient spawning is not enabled remotely just by loading a farm sector.
- No artificial taming speed, food supply, fuel refill or forced creature despawn immunity.
- The underlying loader also instantiates other supported objects in active sectors; signs are not an isolation boundary for all world simulation.

## Installation

1. Stop your dedicated server and back up your world (.db and .fwl), config and plugins.
2. Install a compatible BepInExPack for Valheim on the **server**.
3. Extract `plugins/FarmChunkServer.dll` into the server's `BepInEx/plugins/FarmChunkServer/` directory, or install the package using a compatible server mod manager.
4. Remove any older FarmChunkServer DLL. Do not run competing chunk-loader plugins, including QuanChunkLoader, ChunkLoader or ChunkLoaderFix.
5. Start the server and verify the BepInEx log. Players should not need a client mod. Check vanilla client connectivity on your test server.

This package contains only the server plugin. [FarmChunkClient](https://thunderstore.io/c/valheim/p/asboldyrev/FarmChunkClient/) is a separate optional client mod and is not included or required. Jotunn is not required.

## Optional client companion

Install [FarmChunkClient](https://thunderstore.io/c/valheim/p/asboldyrev/FarmChunkClient/) on your own game client to display read-only farm statistics, creature counts, saved taming progress bars and temporary farm markers on the world map. It also provides standalone chunk boundaries and a chunk compass HUD. Version 0.8.0 adds production statistics in FARM sectors and uses [ValheimModCore 0.2.1](https://thunderstore.io/c/valheim/p/asboldyrev/ValheimModCore/) for its UI and settings. Production is grouped by building type and state in `[FARM]` sectors. Queued materials, fuel, stored output and progress are shown when available. Unknown or unloaded states are explicit rather than assumed active. The server administrator can disable statistics sharing. Players without the client mod can still join; no client or Core installation is required on the dedicated server.

## Using signs

Build a normal sign in the same sector as the farm and enter one of the commands above. Place additional signs for combined modes. Remove or edit the last applicable sign to deactivate that mode. New signs can take up to 60 seconds to be discovered; known signs are checked every 10 seconds.

For `[TAME]` or `[TAME+BREED]`, feed each animal and wait nearby until it has successfully started taming (yellow hearts / saved progress). Merely placing food nearby does not qualify. Only persistent creatures with a started vanilla taming timer are eligible. Normal food, alert, movement and despawn rules still apply. Use `[TAME+BREED] Animals` (the farm name is optional) or add a separate `[BREED]` sign in the same sector if you want completed tames to continue being simulated and breeding. Each animal transitions independently; newly introduced animals can still be tamed while the others breed.

For `[SPAWNER]`, place the sign in the same sector and within the original trigger range of a greydwarf nest or surtling geyser. No other spawner types are supported by this mode.

## Configuration

File: `BepInEx/config/local.valheim.farmchunkserver.cfg`

| Setting | Default | Description |
| --- | --- | --- |
| Enabled | true | Enable sign-controlled sectors. |
| MaxZones | 4 | Concurrent active sectors (1–16). |
| Simulate tames in loaded zones | true | Enable remote breeding in BREED sectors. |
| Simulate taming in loaded zones | true | Enable remote taming in TAME sectors. |
| Empty-server window in minutes | 0 | Optional limited world-clock advancement after the last player leaves (0–240 minutes). |
| Despawn protection | false | Optional protection for ground items near eligible stations/spawners; not animal protection. |
| Summary interval seconds | 300 | Periodic server statistics interval. |
| Share farm statistics | true | Allow compatible optional clients to request read-only sector statistics, including coordinates. |

Active sectors keep priority if the limit is reached. Keep at least one player online for initial testing; offline operation with an empty server is not guaranteed. Anyone allowed to edit a sign can request a farm sector. Consider access control and the performance impact of active sectors.

## Known limitations

- Dedicated-server only. Not a standalone single-player mod.
- Animals and objects must remain in the applicable active sector. Test boundaries and ownership transitions.
- Ordinary creature despawn rules are unchanged. This mod cannot restore disappeared animals.
- Performance on large worlds, all creature types, egg hatching and compatibility with other mods are not comprehensively verified.
- The author reported successful testing of the 0.5.0 update. Full coverage of night-spawned animals, restarts, ownership transitions, empty-server behavior and clean-client compatibility remains limited.

## Source and feedback

[Source code for 0.5.0](https://github.com/asboldyrev/FarmChunkServer/tree/release/server-0.5.0) · [Report a bug](https://github.com/asboldyrev/FarmChunkServer/issues)

Please include the mod and game versions, relevant server log, sign text, and reproducible steps. Do not include passwords or private server credentials.

## Credits and license

Adapted from [QuanChunkLoader by Quanheim and contributors](https://github.com/Quanheim/QuanChunkLoader), MIT licensed. Original license and third-party notices are included. FarmChunkServer development uses AI-assisted code generation; the upstream project is credited separately. No game DLLs or original game assets are bundled.

