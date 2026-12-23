using HarmonyLib;
using QuanChunkLoader.Core;

namespace QuanChunkLoader.Patches
{
    // A just-completed tame can still have a live instance until the next scene pass.
    // In a remote TAME-only zone do not let that transition start breeding.
    // Near real players leave all vanilla behavior intact.
    [HarmonyPatch(typeof(Procreation), "Procreate")]
    internal static class NoRemoteBreedingInTameOnly
    {
        private static bool Prefix(Procreation __instance)
        {
            if (!ServerLoader.Running) return true;
            var pos = __instance.transform.position;
            var zone = ZoneSystem.GetZone(pos);
            return !FarmSigns.Tames(zone) || FarmSigns.Breeds(zone) || ServerLoader.PlayerNear(pos);
        }
    }
}
