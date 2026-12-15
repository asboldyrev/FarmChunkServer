# FarmChunkServer 0.3.0 (experimental)
Server-only BepInEx 5 mod, adapted from QuanChunkLoader (MIT; see notices). No custom prefabs or client mod required.
0.1.2 was tested with production, boar breeding and greydwarf loot on a dedicated server. 0.1.3 changes require fresh testing.

## Usage
Ordinary signs with exact text [FARM], [BREED], [SPAWNER]. One 64 m zone per sign; modes combine; MaxZones defaults to 4. SPAWNER only supports greydwarf nests and surtling geysers (Spawner_imp_respawn), within the original trigger range and same zone as the sign. Vanilla respawn and base checks are retained. Ambient spawning is not enabled remotely.

## Configuration
Existing config keys remain for active settings. Old unused keys can remain in existing config files. Despawn protection defaults to false for new configs; explicitly set the old value to false to disable it on upgrade.
Summary level: Minimal (no periodic report), Normal (default), Detailed (per-zone counts of creature and item ZDOs by prefab, not item stack quantities). Summary interval seconds: 300 by default, 30–3600. Log detail is a separate technical diagnostic switch; Info recommended.
Signs are discovered by startup scan, every 60 seconds by reconciliation, and on local Sign.Awake; known signs are checked every 10 seconds. New remote signs can take up to 60 seconds to discover.
Empty-server window remains unchanged. No fuel or weather overrides.
## Build
dotnet build src/FarmChunkServer.csproj -c Release
Only distribute the DLL and license notices. Back up your world before testing. Do not mix multiple FarmChunkServer DLL versions.

## Optional client integration (0.2.0)
FarmChunkClient may request read-only statistics from the connected dedicated server on opening F2. Direct peer RPC, protocol v1, no unsolicited messages to vanilla clients, requests throttled to one per 5 seconds per peer, cached snapshot for 5 seconds. All connected players may see farm sector coordinates when Client integration / Share farm statistics is true (default). False returns disabled without farm data. No changes to farm mechanics. Counts include persistent ZDOs, ground item stack units, creature prefabs and spawner presence (not proof of spawning). No pregnancy or hunger state yet. Both mods work independently; runtime network tests required.

## Farm names (0.3.0)
Existing exact signs continue to work. Optional name after whitespace: `[BREED] Boars`, `[SPAWNER] Surtlings`, `[FARM] Workshop`. One name per sector; when multiple named signs disagree, lexicographically first name is used. Names are limited to 64 characters, control/markup characters stripped. Rename by editing the sign; remove the command to deactivate. RPC v1 statistics unchanged, with optional trailing encoded names field; old clients ignore it. No change to farm simulation or empty-server timer. No new extractor or crop features. Performance changes limited to avoiding a redundant classification in stats snapshot; profiling remains pending.
