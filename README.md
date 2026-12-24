# FarmChunkServer 0.4.0 (experimental)
Server-only BepInEx 5 mod, adapted from QuanChunkLoader (MIT; see notices). No custom prefabs or client mod required.
0.1.2 was tested with production, boar breeding and greydwarf loot on a dedicated server. Basic `[TAME]` behavior and client taming progress were confirmed by the author in game on 24 December 2026. Other edge cases still require targeted testing.

## Usage
Ordinary signs with commands [FARM], [BREED], [TAME], [SPAWNER]. One 64 m zone per sign; modes combine; MaxZones defaults to 4. SPAWNER only supports greydwarf nests and surtling geysers (Spawner_imp_respawn), within the original trigger range and same zone as the sign. Vanilla respawn and base checks are retained. Ambient spawning is not enabled remotely.

## Configuration
Existing config keys remain for active settings. Old unused keys can remain in existing config files. Despawn protection defaults to false for new configs; explicitly set the old value to false to disable it on upgrade.
Summary level: Minimal (no periodic report), Normal (default), Detailed (per-zone counts of creature and item ZDOs by prefab, not item stack quantities). Summary interval seconds: 300 by default, 30–3600. Log detail is a separate technical diagnostic switch; Info recommended.
Signs are discovered by startup scan, every 60 seconds by reconciliation, and on local Sign.Awake; known signs are checked every 10 seconds. New remote signs can take up to 60 seconds to discover.
Empty-server window remains unchanged. No fuel or weather overrides.
## Build
dotnet build src/FarmChunkServer.csproj -c Release
Only distribute the DLL and license notices. Back up your world before testing. Do not mix multiple FarmChunkServer DLL versions.

## Optional client integration (0.2.0)
[FarmChunkClient](https://thunderstore.io/c/valheim/p/asboldyrev/FarmChunkClient/) may request read-only statistics from the connected dedicated server on opening F2. Direct peer RPC, protocol v1, no unsolicited messages to vanilla clients, requests throttled to one per 5 seconds per peer, cached snapshot for 5 seconds. All connected players may see farm sector coordinates when Client integration / Share farm statistics is true (default). False returns disabled without farm data. No changes to farm mechanics. Counts include persistent ZDOs, ground item stack units, creature prefabs and spawner presence (not proof of spawning). No pregnancy or hunger state yet. Both mods work independently. The author confirmed statistics and taming progress with FarmChunkClient 0.7.4; complete compatibility coverage remains pending.

## Farm names (0.3.0)
Existing exact signs continue to work. Optional name after whitespace: `[BREED] Boars`, `[SPAWNER] Surtlings`, `[FARM] Workshop`. One name per sector; when multiple named signs disagree, lexicographically first name is used. Names are limited to 64 characters, control/markup characters stripped. Rename by editing the sign; remove the command to deactivate. RPC v1 statistics unchanged, with optional trailing encoded names field; old clients ignore it. No change to farm simulation or empty-server timer. No new extractor or crop features. Performance changes limited to avoiding a redundant classification in stats snapshot; profiling remains pending.

## Autonomous taming (0.4.0 experimental)
Add a normal sign `[TAME]` (or `[TAME] Asksvin taming`) inside the pen's sector. First feed each animal and stay until a successful vanilla taming tick (yellow hearts / saved progress); merely dropping food is not sufficient. Only persistent, untamed creatures with a Tameable prefab and a saved vanilla timer below that prefab's full taming duration qualify. No species whitelist, timer writes, artificial feeding, forced calm, fake player or forced despawn-flag changes. Vanilla hunger, alert, pathfinding, timing, ownership handoff and day/event-despawn rules still apply. The mode cannot recover animals that already disappeared. No remote ambient spawning is enabled. Other loaded object behavior is unchanged.

Use a separate `[BREED]` sign in the same sector to continue simulating completed tames and breeding. TAME alone does not retain fully tamed animals for remote simulation; nearby players still get vanilla behavior. Existing sector limits, sign names and empty-server timer apply. The new server config `[2 - Tamed Creatures] Simulate taming in loaded zones = true` can disable unattended taming independently of breeding. The stats protocol v1 retains the original response and names field; a second optional trailing field carries saved progress groups (up to 16 per sector, omitted count shown). Older clients can still read the original counts; new clients accept old responses. The percent reflects saved progress, not a guarantee of an actively advancing tick.

### 0.4.0 additional acceptance checks
Basic sign operation and taming progress display have passed author testing. The following broader scenarios are retained as a test plan, not a claim that every scenario has passed.
- Start taming two animals (e.g. Asksvin) in one sector with food, wait for a successful tick, then leave while another player remains online. Observe F2 progress from another sector and return to check both animals. Include a completely untouched wild animal: it must not become remotely eligible.
- Repeat with a hungry or alerted animal, with food exhausted, with the TAME sign removed, and after a server restart. Verify normal pauses and resumption, no artificial progress and no changes outside the tagged sector.
- Test a TAME-only zone and then TAME + BREED; once tame, breeding must require BREED for unattended operation. Test night-spawned animals separately after their first tick and after dawn; no general despawn immunity is added. Test boundary crossings and normal player ownership transfer.
- Check the old client against new server and new client against old server, F2 when no taming data exists, mixed icons, and groups with different percentages. Check server logs, frame time and unexpected creature losses. Back up the world before installing. Actual in-game behavior has not been validated by source changes or parser tests alone.
