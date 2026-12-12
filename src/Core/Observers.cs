using System.Collections.Generic;
using System.Linq;
namespace QuanChunkLoader.Core
{
    internal static class Observers
    {
        internal static readonly HashSet<Vector2s> Forced = new HashSet<Vector2s>();
        internal static int ForcedVersion;
        internal static bool IsForced(Vector2s zone) => Forced.Contains(zone);
        internal static bool IsInterior(Vector2s zone)
        {
            for (int x=-1; x<=1; x++) for (int y=-1; y<=1; y++)
                if (!Forced.Contains(new Vector2s(zone.x+x, zone.y+y))) return false;
            return true;
        }
        internal static void ServerStart() { Forced.Clear(); ForcedVersion++; FarmSigns.Reset(); FarmSigns.Tick(); }
        internal static void ServerStop() { FarmSigns.Reset(); Forced.Clear(); ForcedVersion++; }
        internal static void ServerTick() => FarmSigns.Tick();
        internal static void Rebuild(string reason)
        {
            var next = new HashSet<Vector2s>();
            FarmSigns.AddZones(next);
            if (Forced.SetEquals(next)) return;
            Forced.Clear(); Forced.UnionWith(next); ForcedVersion++;
            Log.Info("Forced zones ("+reason+"): "+string.Join("; ", Forced.Select(z=>$"{z.x},{z.y}")));
        }
        internal static string PlayerName(long uid)
        {
            if (uid==0) return "nobody";
            if (uid==ZDOMan.GetSessionID()) return "server";
            var peer=ZNet.instance.GetPeer(uid);
            return peer!=null ? peer.m_playerName : $"offline player {uid}";
        }
    }
    internal static class Phantoms
    {
        internal static bool AnyWithin(UnityEngine.Vector3 point,float range) => FarmSigns.PhantomWithin(point,range);
        internal static bool AnyActive => FarmSigns.AnyPhantom;
    }
}
