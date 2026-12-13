# FarmChunkClient 0.1.0 (experimental)
Standalone local BepInEx 5 plugin. No server plugin or custom prefabs, no RPCs, no changes to world saves.
Install FarmChunkClient.dll into the local game's BepInEx/plugins/FarmChunkClient directory. Disable ZoneScouter before testing.
F6 toggles overlay (off at startup), F7 cycles terrain lines / wall outlines / corner posts, F8 cycles 1x1 / 3x3 / 5x5. Current zone edges brighter. Coordinates and distances to edges shown on screen. Settings in BepInEx/config/local.valheim.farmchunkclient.cfg.
Uses ZoneSystem coordinates and terrain height queries. Missing terrain samples are skipped rather than drawn at incorrect heights. Visuals are pooled and refreshed once per second or when moving between zones. No colliders.
Wall mode draws outlines, not filled transparent walls. No minimap or F2 integration yet. Build success does not establish runtime compatibility; test on the current client.
