using System.Collections.Generic;

namespace QuanChunkLoader.Core
{
    internal enum Kind
    {
        UnknownPrefab,
        Player,
        Creature,
        Ship,
        Container,
        Station,
        Item,
        Plant,
        Piece,
        Other
    }

    /// <summary>
    /// What a ZDO is, from its prefab, cached per prefab hash. Drives which objects the server loads and claims in
    /// loaded zones, and the categories in log lines.
    /// </summary>
    internal static class ObjectKinds
    {
        private static readonly Dictionary<int, Kind> Cache = new Dictionary<int, Kind>();

        /// <summary>Set on a creature the server spawned in a loaded zone (a phantom-run spawner): it runs as normal.</summary>
        internal const string PhantomSpawnedKey = "FCS_phantom";

        internal static Kind Of(ZDO zdo) => Of(zdo.GetPrefab());

        internal static Kind Of(int prefabHash)
        {
            if (Cache.TryGetValue(prefabHash, out var kind))
            {
                return kind;
            }
            var prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefabHash) : null;
            kind = prefab == null ? Kind.UnknownPrefab : Classify(prefab);
            // Don't cache "unknown" before the scene exists: prefabs may not be registered yet.
            if (ZNetScene.instance != null)
            {
                Cache[prefabHash] = kind;
            }
            return kind;
        }

        private static Kind Classify(UnityEngine.GameObject prefab)
        {
            if (prefab.GetComponent<Player>() != null) return Kind.Player;
            if (prefab.GetComponent<Character>() != null) return Kind.Creature;
            if (prefab.GetComponent<Ship>() != null) return Kind.Ship;
            if (prefab.GetComponent<Container>() != null) return Kind.Container;
            if (prefab.GetComponent<Smelter>() != null || prefab.GetComponent<Fermenter>() != null ||
                prefab.GetComponent<Beehive>() != null || prefab.GetComponent<CookingStation>() != null ||
                prefab.GetComponent<SapCollector>() != null)
                return Kind.Station;
            if (prefab.GetComponent<ItemDrop>() != null) return Kind.Item;
            if (prefab.GetComponent<Pickable>() != null || prefab.GetComponent<Plant>() != null) return Kind.Plant;
            if (prefab.GetComponent<Piece>() != null) return Kind.Piece;
            return Kind.Other;
        }

        private static readonly Dictionary<int, bool> StaysPutCache = new Dictionary<int, bool>();

        /// <summary>
        /// Whether the object stays where it is: saved with the world and its prefab has no ZSyncTransform (the
        /// component that sends a moving object's position). Pieces, stations, containers and plants do.
        /// </summary>
        internal static bool StaysPut(ZDO zdo)
        {
            if (!zdo.Persistent)
            {
                return false;
            }
            var hash = zdo.GetPrefab();
            if (StaysPutCache.TryGetValue(hash, out var staysPut))
            {
                return staysPut;
            }
            var prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(hash) : null;
            if (prefab == null)
            {
                return false;
            }
            staysPut = prefab.GetComponent<ZSyncTransform>() == null;
            StaysPutCache[hash] = staysPut;
            return staysPut;
        }

        internal static bool IsTame(ZDO zdo) => zdo.GetBool(ZDOVars.s_tamed);

        // Read vanilla ZDO progress without instantiating or mutating a wild animal.
        // Missing timer, full timer and non-tameable prefabs are not eligible.
        internal static bool TryTamingProgress(ZDO zdo, out int percent)
        {
            percent = 0;
            if (zdo == null || IsTame(zdo)) return false;
            float remaining = zdo.GetFloat(ZDOVars.s_tameTimeLeft, -1f);
            if (remaining < 0f || ZNetScene.instance == null) return false;
            var prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
            var tameable = prefab != null ? prefab.GetComponent<Tameable>() : null;
            return tameable != null && TamingProgress.TryPercent(tameable.m_tamingTime, remaining, out percent);
        }

        /// <summary>A short category for logs: tames are told apart from wild creatures.</summary>
        internal static string Category(ZDO zdo)
        {
            var kind = Of(zdo);
            if (kind == Kind.Creature)
            {
                return IsTame(zdo) ? "tames" : TryTamingProgress(zdo, out _) ? "taming" : "creatures";
            }
            switch (kind)
            {
                case Kind.UnknownPrefab: return "unknown";
                case Kind.Player: return "players";
                case Kind.Ship: return "ships";
                case Kind.Container: return "containers";
                case Kind.Station: return "stations";
                case Kind.Item: return "items";
                case Kind.Plant: return "plants";
                case Kind.Piece: return "pieces";
                default: return "other";
            }
        }

        /// <summary>
        /// Whether the server instantiates this object in a loaded zone (docs/design.md: Tames, Wild creatures,
        /// Safety rules). Players load as in vanilla; unknown prefabs never do, or the game would delete them.
        /// </summary>
        internal static bool ServerLoads(ZDO zdo)
        {
            switch (Of(zdo))
            {
                case Kind.UnknownPrefab:
                    return false;
                case Kind.Creature:
                    // BREED runs fully tamed animals; TAME only runs persistent animals with saved progress.
                    // Keep the existing narrowly scoped phantom-spawner exception for wild creatures.
                    var zone = zdo.GetSector();
                    if (IsTame(zdo)) return Settings.SimulateTames.Value && FarmSigns.Breeds(zone);
                    return (Settings.SimulateTaming.Value && FarmSigns.Tames(zone) && zdo.Persistent &&
                            TryTamingProgress(zdo, out _)) ||
                           (FarmSigns.HasSpawner(zone) && zdo.GetBool(PhantomSpawnedKey));
                default:
                    return true;
            }
        }

        /// <summary>
        /// Whether the server may take ownership of this object while no player is near it: only objects it runs
        /// itself, that persist, and that nobody is using.
        /// </summary>
        internal static bool ServerClaims(ZDO zdo)
        {
            return zdo.Persistent && Of(zdo) != Kind.Player && ServerLoads(zdo) && zdo.GetInt(ZDOVars.s_inUse) == 0;
        }
    }
}
