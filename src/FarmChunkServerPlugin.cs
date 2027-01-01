using BepInEx;
using HarmonyLib;
using QuanChunkLoader.Core;
namespace QuanChunkLoader
{
    [BepInPlugin("local.valheim.farmchunkserver", "FarmChunkServer", "0.5.0")]
    [BepInIncompatibility("quandru.QuanChunkLoader")]
    [BepInIncompatibility("com.Frogger.ChunkLoader")]
    [BepInIncompatibility("com.zeecamelsnake.ChunkLoaderFix")]
    public sealed class QuanChunkLoaderPlugin : BaseUnityPlugin
    {
        internal static QuanChunkLoaderPlugin Instance { get; private set; }
        private readonly Harmony harmony = new Harmony("local.valheim.farmchunkserver");
        private void Awake()
        {
            if (!UnityEngine.Application.isBatchMode) { Logger.LogWarning("Dedicated server only"); return; }
            Instance = this;
            Log.Source = Logger;
            Settings.Bind(Config);
            FarmSigns.Bind(Config);
            try
            {
                harmony.PatchAll(typeof(QuanChunkLoaderPlugin).Assembly);
                RadiationPause.Apply(harmony);
                NavMeshUnreadable.Apply(harmony);
                gameObject.AddComponent<ServerLoader>();
                StatsRpc.Bind(Config);
                gameObject.AddComponent<StatsRpc>();
                Logger.LogInfo("FarmChunkServer 0.5.0 loaded");
            }
            catch (System.Exception ex)
            {
                harmony.UnpatchSelf();
                Logger.LogError(ex);
            }
        }
        private void Update() { if (Instance == this) NavMeshUnreadable.Tick(); }
        private void OnDestroy() { harmony.UnpatchSelf(); }
    }
}

