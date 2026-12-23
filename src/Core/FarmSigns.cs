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
        [Flags] private enum Mode { None = 0, Farm = 1, Breed = 2, Spawner = 4, Tame = 8 }
        private static ConfigEntry<int> _max;
        private static ConfigEntry<bool> _enabled;
        private static Dictionary<Vector2s, Mode> _modes = new Dictionary<Vector2s, Mode>();
        private static Dictionary<Vector2s,string> _names = new Dictionary<Vector2s,string>();
        private static List<Vector3> _phantoms = new List<Vector3>();
        private static float _next;
        private static string _lastError;
        private static int _lastIgnored;
        private static readonly HashSet<ZDOID> SignIds = new HashSet<ZDOID>();
        private static readonly Dictionary<int, bool> SignPrefabs = new Dictionary<int, bool>();
        private static float _nextReconcile;
        private static bool _reconciled;

        internal static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("FarmChunkServer", "Enabled", true, "Enable sign-controlled farm zones.");
            _max = config.Bind("FarmChunkServer", "MaxZones", 4, new ConfigDescription("Maximum active sign-controlled zones. Existing active zones have priority.", new AcceptableValueRange<int>(1, 16)));
        }

        internal static void Reset()
        {
            _modes.Clear(); _names.Clear(); _phantoms.Clear(); _next = 0; _lastError = null; _lastIgnored = 0;
            SignIds.Clear(); SignPrefabs.Clear(); _nextReconcile = 0; _reconciled = false;
        }

        private static Mode ReadMode(string text,out string name)
        {
            name="";
            text=(text??"").Trim();
            int end=text.IndexOf(']');
            if(end<0 || (end+1<text.Length && !char.IsWhiteSpace(text[end+1]))) return Mode.None;
            Mode mode;
            switch(text.Substring(0,end+1).ToUpperInvariant())
            {
                case "[FARM]": mode=Mode.Farm;break;
                case "[BREED]": mode=Mode.Breed;break;
                case "[TAME]": mode=Mode.Tame;break;
                case "[SPAWNER]": mode=Mode.Spawner;break;
                default:return Mode.None;
            }
            name=new string(text.Substring(end+1).Select(c=>char.IsControl(c)||c=='<'||c=='>'?' ':c).ToArray()).Trim();
            if(name.Length>64) name=name.Substring(0,64).Trim();
            return mode;
        }

        internal static void Tick()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 10f;
            var next = new Dictionary<Vector2s, Mode>();
            var phantoms = new List<Vector3>();
            var names = new Dictionary<Vector2s,string>();
            try
            {
                var candidates = new Dictionary<Vector2s, Mode>();
                var positions = new Dictionary<Vector2s, List<Vector3>>();
                if (_enabled.Value)
                {
                    // Full discovery at startup and once per minute; cheap checks of known signs every 10 seconds.
                    // Discover newly built signs immediately when their normal Sign component awakens.
                    if (!_reconciled || Time.realtimeSinceStartup >= _nextReconcile)
                    {
                        SignIds.Clear();
                        foreach (var zdo in GameAccess.ObjectsById(ZDOMan.instance).Values)
                            if (IsSign(zdo)) SignIds.Add(zdo.m_uid);
                        _reconciled = true;
                        _nextReconcile = Time.realtimeSinceStartup + 60f;
                    }
                    foreach (var id in SignIds.ToArray())
                    {
                        var zdo = ZDOMan.instance.GetZDO(id);
                        if (!IsSign(zdo)) { SignIds.Remove(id); continue; }
                        var mode = ReadMode(zdo.GetString(ZDOVars.s_text, ""),out var name);
                        if (mode == Mode.None) continue;
                        var zone = zdo.GetSector();
                        if(name.Length>0 && (!names.TryGetValue(zone,out var oldName) || string.CompareOrdinal(name,oldName)<0)) names[zone]=name;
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
                next.Clear(); names.Clear(); phantoms.Clear(); _reconciled = false;
                if (_lastError != ex.Message) Log.Warning("FarmChunkServer: disabling farm zones: " + ex.Message);
                _lastError = ex.Message;
            }
            var changed = next.Count != _modes.Count || next.Any(kv => !_modes.TryGetValue(kv.Key, out var old) || old != kv.Value);
            _modes = next; _names = names; _phantoms = phantoms;
            if (changed)
            {
                Log.Info("FarmChunkServer active: " + (next.Count == 0 ? "none" : string.Join("; ", next.Select(kv => $"{kv.Key.x},{kv.Key.y}={kv.Value}"))));
                Observers.Rebuild("farm signs");
            }
        }

        private static bool IsSign(ZDO zdo)
        {
            if (zdo == null || !zdo.Persistent) return false;
            var hash = zdo.GetPrefab();
            if (!SignPrefabs.TryGetValue(hash, out var result))
            {
                var prefab = ZNetScene.instance.GetPrefab(hash);
                if (prefab == null) return false;
                result = prefab.GetComponent<Sign>() != null;
                SignPrefabs[hash] = result;
            }
            return result;
        }

        internal static void NoteSign(Sign sign)
        {
            if (!ServerLoader.Running) return;
            var zdo = sign.GetComponent<ZNetView>()?.GetZDO();
            if (zdo != null && zdo.Persistent) SignIds.Add(zdo.m_uid);
        }

        internal static string ModeName(Vector2s zone) => _modes.TryGetValue(zone, out var mode) ? mode.ToString() : "None";
        internal static bool AllowsSurtling(CreatureSpawner spawner)
        {
            var pos = spawner.transform.position;
            return ServerLoader.Running && !ServerLoader.PlayerNear(pos) &&
                Utils.GetPrefabName(spawner.gameObject) == "Spawner_imp_respawn" &&
                PhantomWithin(pos, spawner.m_triggerDistance);
        }

        internal static void AddZones(HashSet<Vector2s> into) => into.UnionWith(_modes.Keys);
        internal static string FarmName(Vector2s zone) => _modes.ContainsKey(zone) && _names.TryGetValue(zone,out var name) ? name : "";
        internal static int Count => _modes.Count;
        internal static int MaxZones => _max.Value;
        internal static int WaitingZones => _lastIgnored;
        internal static bool Breeds(Vector2s zone) => _modes.TryGetValue(zone, out var mode) && (mode & Mode.Breed) != 0;
        internal static bool Tames(Vector2s zone) => _modes.TryGetValue(zone, out var mode) && (mode & Mode.Tame) != 0;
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

    [HarmonyPatch(typeof(Sign), "Awake")]
    internal static class TrackFarmSigns
    {
        private static void Postfix(Sign __instance) => FarmSigns.NoteSign(__instance);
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
