using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace QuanChunkLoader.Core
{
    // Server-only adapter. No new prefabs, client RPCs or fake player objects.
    internal static class FarmSigns
    {
        [Flags] private enum Mode { None = 0, Farm = 1, Breed = 2, Spawner = 4 }
        private static ConfigEntry<int> _max;
        private static ConfigEntry<bool> _enabled;
        private static Dictionary<Vector2s, Mode> _modes = new Dictionary<Vector2s, Mode>();
        private static List<Vector3> _phantoms = new List<Vector3>();
        private static float _next;
        private static string _lastError;
        private static int _lastIgnored;

        internal static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("FarmChunkServer", "Enabled", true, "Enable sign-controlled farm zones.");
            _max = config.Bind("FarmChunkServer", "MaxZones", 4, new ConfigDescription("Maximum active sign-controlled zones. Existing active zones have priority.", new AcceptableValueRange<int>(1, 16)));
        }

        internal static void Reset()
        {
            _modes.Clear(); _phantoms.Clear(); _next = 0; _lastError = null; _lastIgnored = 0;
        }

        private static Mode ReadMode(string text)
        {
            switch ((text ?? "").Trim().ToUpperInvariant())
            {
                case "[FARM]": return Mode.Farm;
                case "[BREED]": return Mode.Breed;
                case "[SPAWNER]": return Mode.Spawner;
                default: return Mode.None;
            }
        }

        internal static void Tick()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 10f;
            var next = new Dictionary<Vector2s, Mode>();
            var phantoms = new List<Vector3>();
            try
            {
                var candidates = new Dictionary<Vector2s, Mode>();
                var positions = new Dictionary<Vector2s, List<Vector3>>();
                if (_enabled.Value)
                {
                    // Read saved ZDOs, including unloaded zones. No zone activation is
                    // needed for discovery. Cache prefab classification for this pass.
                    var signPrefabs = new Dictionary<int, bool>();
                    foreach (var zdo in GameAccess.ObjectsById(ZDOMan.instance).Values)
                    {
                        if (zdo == null || !zdo.Persistent) continue;
                        var hash = zdo.GetPrefab();
                        if (!signPrefabs.TryGetValue(hash, out var isSign))
                        {
                            var prefab = ZNetScene.instance.GetPrefab(hash);
                            isSign = prefab != null && prefab.GetComponent<Sign>() != null;
                            signPrefabs[hash] = isSign;
                        }
                        if (!isSign) continue;
                        var mode = ReadMode(zdo.GetString(ZDOVars.s_text, ""));
                        if (mode == Mode.None) continue;
                        var zone = zdo.GetSector();
                        candidates.TryGetValue(zone, out var previous);
                        candidates[zone] = previous | mode;
                        if (mode == Mode.Spawner)
                        {
                            if (!positions.TryGetValue(zone, out var list))
                                positions[zone] = list = new List<Vector3>();
                            list.Add(zdo.GetPosition());
                        }
                    }
                }
                // Keep existing active zones when possible; deterministic order on restart.
                foreach (var zone in candidates.Keys.OrderBy(z => _modes.ContainsKey(z) ? 0 : 1)
                    .ThenBy(z => z.x).ThenBy(z => z.y).Take(_max.Value))
                {
                    next[zone] = candidates[zone];
                    if (positions.TryGetValue(zone, out var list)) phantoms.AddRange(list);
                }
                int ignored = candidates.Count - next.Count;
                if (ignored != _lastIgnored)
                {
                    Log.Info("FarmChunkServer: zones waiting for a free slot: " + ignored);
                    _lastIgnored = ignored;
                }
                _lastError = null;
            }
            catch (Exception ex)
            {
                next.Clear(); phantoms.Clear();
                if (_lastError != ex.Message) Log.Warning("FarmChunkServer: disabling farm zones: " + ex.Message);
                _lastError = ex.Message;
            }
            var changed = next.Count != _modes.Count || next.Any(kv => !_modes.TryGetValue(kv.Key, out var old) || old != kv.Value);
            _modes = next; _phantoms = phantoms;
            if (changed)
            {
                Log.Info("FarmChunkServer active: " + (next.Count == 0 ? "none" : string.Join("; ", next.Select(kv => $"{kv.Key.x},{kv.Key.y}={kv.Value}"))));
                Observers.Rebuild("farm signs");
            }
        }

        internal static void AddZones(HashSet<Vector2s> into) => into.UnionWith(_modes.Keys);
        internal static int Count => _modes.Count;
        internal static bool Breeds(Vector2s zone) => _modes.TryGetValue(zone, out var mode) && (mode & Mode.Breed) != 0;
        internal static bool HasSpawner(Vector2s zone) => _modes.TryGetValue(zone, out var mode) && (mode & Mode.Spawner) != 0;
        internal static bool AnyPhantom => _phantoms.Count != 0;
        internal static bool PhantomWithin(Vector3 point, float range)
        {
            if (!HasSpawner(ZoneSystem.GetZone(point))) return false;
            foreach (var p in _phantoms)
                if (ZoneSystem.GetZone(p).Equals(ZoneSystem.GetZone(point)) && Vector3.Distance(p, point) < range) return true;
            return false;
        }
        internal static bool AllowsNest(SpawnArea area)
        {
            var pos = area.transform.position;
            return ServerLoader.Running && HasSpawner(ZoneSystem.GetZone(pos)) &&
                !ServerLoader.PlayerNear(pos) &&
                Utils.GetPrefabName(area.gameObject) == "Spawner_GreydwarfNest" &&
                PhantomWithin(pos, area.m_triggerDistance);
        }
    }

    // Do not simulate ambient/event spawn updates merely because a farm zone is loaded.
    // A real nearby player retains vanilla behavior; the nest uses SpawnArea, not SpawnSystem.
    [HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
    internal static class NoRemoteAmbientSpawns
    {
        private static bool Prefix(SpawnSystem __instance)
        {
            if (!ServerLoader.Running) return true;
            var pos = __instance.transform.position;
            return !Observers.IsForced(ZoneSystem.GetZone(pos)) || ServerLoader.PlayerNear(pos);
        }
    }
}
