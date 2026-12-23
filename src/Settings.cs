using BepInEx.Configuration;

namespace QuanChunkLoader
{
    internal enum LogDetail { Info, Debug, Trace }
    internal enum SummaryLevel { Minimal, Normal, Detailed }
    internal static class Settings
    {
        internal static ConfigEntry<bool> SimulateTames, SimulateTaming, DespawnProtection, DailyFile, PauseRadiation, SuppressUnreadableNavMesh;
        internal static ConfigEntry<int> EmptyServerMinutes, DaysToKeep, SummaryIntervalSeconds;
        internal static ConfigEntry<LogDetail> Detail;
        internal static ConfigEntry<SummaryLevel> Summary;
        internal static void Bind(ConfigFile config)
        {
            SimulateTames = config.Bind("2 - Tamed Creatures", "Simulate tames in loaded zones", true, "Simulate tames only in BREED zones.");
            SimulateTaming = config.Bind("2 - Tamed Creatures", "Simulate taming in loaded zones", true, "Continue vanilla taming of already-started persistent creatures in TAME zones only.");
            EmptyServerMinutes = config.Bind("3 - Empty server", "Empty-server window in minutes", 0,
                new ConfigDescription("Advance the world clock after the last player leaves while a farm zone is active. Zero disables.", new AcceptableValueRange<int>(0, 240)));
            DespawnProtection = config.Bind("5 - Despawn protection", "Despawn protection", false, "Optional server-side protection of drops near stations and active spawners. Existing config values are retained.");
            Detail = config.Bind("7 - Logging", "Log detail", LogDetail.Info, "Technical diagnostic verbosity; keep Info for normal use.");
            DailyFile = config.Bind("7 - Logging", "Write a daily log file", false, "Also write FarmChunkServer logs to disk.");
            DaysToKeep = config.Bind("7 - Logging", "Days of daily files to keep", 14, new ConfigDescription("Retention in days.", new AcceptableValueRange<int>(1,365)));
            Summary = config.Bind("7 - Logging", "Summary level", SummaryLevel.Normal, "Minimal: no periodic summary; Normal: totals; Detailed: totals and per-zone prefab counts.");
            SummaryIntervalSeconds = config.Bind("7 - Logging", "Summary interval seconds", 300, new ConfigDescription("Seconds between summaries.", new AcceptableValueRange<int>(30,3600)));
            PauseRadiation = config.Bind("8 - Unattended bases", "Pause Eitr radiation while nobody is near", true, "Preserve the existing unattended-base safety patch.");
            SuppressUnreadableNavMesh = config.Bind("9 - Known error suppression (personal)", "Vanilla default model collider no read access", false, "Suppress known unreadable model navmesh warnings.");
        }
    }
}
