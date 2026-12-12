#!/usr/bin/env python3
"""Create a separate FarmChunkServer source tree from a matching QuanChunkLoader checkout.
No network calls, no deployment, no edits to the original checkout. Stop on any anchor drift.
"""
import argparse
import re
import shutil
from pathlib import Path

HERE = Path(__file__).resolve().parent


def replace_one(text, old, new):
    n = text.count(old)
    if n != 1:
        raise ValueError(f'Expected exactly one occurrence ({n} found): {old[:110]!r}')
    return text.replace(old, new, 1)


def regex_one(text, pattern, replacement):
    result, count = re.subn(pattern, lambda _: replacement, text, flags=re.S)
    if count != 1:
        raise ValueError(f'Expected one regex match ({count} found): {pattern[:110]}')
    return result


def prepare(source, out):
    source, out = source.resolve(), out.resolve()
    if out.exists() or source == out or source in out.parents:
        raise ValueError('Output must be a new directory outside the original checkout.')
    if not (source / 'LICENSE').is_file():
        raise ValueError('Expected upstream LICENSE file.')
    edits = {}
    def load(name):
        return (source / name).read_text(encoding='utf-8-sig')
    def put(name, text):
        edits[name] = text

    name = 'QuanChunkLoaderPlugin.cs'
    s = load(name)
    s = replace_one(s, '"quandru.QuanChunkLoader"', '"local.valheim.farmchunkserver"')
    s = replace_one(s, 'PluginName = "QuanChunkLoader"', 'PluginName = "FarmChunkServer"')
    s = replace_one(s, '[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]',
                    '[NetworkCompatibility(CompatibilityLevel.NotEnforced, VersionStrictness.Minor)]\n    [BepInIncompatibility("quandru.QuanChunkLoader")]')
    s = replace_one(s, 'Settings.Bind(Config);', 'Settings.Bind(Config);\n            FarmSigns.Bind(Config);')
    s = regex_one(s, r'PrefabManager\.OnVanillaPrefabsAvailable\s*\+=\s*AddPieces;', '// Custom prefab registration deliberately disabled.')
    for anchor in ('BuildPermission.Hook();', 'ObserverMap.Hook();', 'ZoneGrid.Hook(gameObject);', 'ObserverMap.ClientUpdate();'):
        s = replace_one(s, anchor, '// Disabled in the server-only fork: ' + anchor)
    s = replace_one(s, 'if (!type.IsDefined(typeof(HarmonyPatch), false))', 'if (type.Name == "RegisterRpcs" || type.Name == "ObserverTakesNoDamage" || !type.IsDefined(typeof(HarmonyPatch), false))')
    s = replace_one(s, 'if (!ApplyPatches())', 'if (!UnityEngine.Application.isBatchMode) { Logger.LogWarning("Dedicated server only."); return; }\n            if (!ApplyPatches())')
    s = replace_one(s, 'Log.Error("Not every patch applied', '_harmony.UnpatchSelf();\n                Log.Error("Not every patch applied')
    put(name, s)

    name = 'Core/Observers.cs'
    s = load(name)
    s = regex_one(s, r'(?:var now = DateTime\.UtcNow\.Ticks;\s*foreach \(var zdo in GameAccess\.ObjectsById\(ZDOMan\.instance\)\.Values\).*?)(?=ZDOMan\.instance\.m_onZDODestroyed \+= OnZDODestroyed;)', 'FarmSigns.Reset();\n            ')
    s = regex_one(s, r'(internal static void Rebuild\(string reason\)\s*\{\s*var next = new HashSet<Vector2s>\(\);).*?(?=var added = next\.Where)', 'internal static void Rebuild(string reason)\n        {\n            var next = new HashSet<Vector2s>();\n            FarmSigns.AddZones(next);\n            ')
    s = replace_one(s, 'internal static void ServerTick()', 'internal static void ServerTick()')
    s = regex_one(s, r'internal static void ServerTick\(\)\s*\{', 'internal static void ServerTick()\n        {\n            FarmSigns.Tick();')
    s = regex_one(s, r'internal static void ServerStop\(\)\s*\{', 'internal static void ServerStop()\n        {\n            FarmSigns.Reset();')
    s = replace_one(s, '{All.Values.Count(o => o.On)} active observer(s)', '{FarmSigns.Count} active sign zone(s)')
    put(name, s)

    name = 'Core/Phantoms.cs'
    s = load(name)
    s = regex_one(s, r'internal static bool AnyWithin\(Vector3 point, float range\)\s*\{.*?internal static bool AnyActive\s*=>\s*ActivePositions.Count > 0;', 'internal static bool AnyWithin(Vector3 point, float range) => FarmSigns.PhantomWithin(point, range);\n        internal static bool AnyActive => FarmSigns.AnyPhantom;')
    put(name, s)

    name = 'Patches/PhantomPatches.cs'
    s = load(name)
    s = replace_one(s, 'PhantomContext.Enter(PhantomContext.CreatureSpawnerAllowed(__instance))', 'PhantomContext.Enter(false)')
    s = replace_one(s, 'PhantomContext.Enter(Settings.PhantomSpawnAreas.Value)', 'PhantomContext.Enter(Settings.PhantomSpawnAreas.Value && FarmSigns.AllowsNest(__instance))')
    put(name, s)

    name = 'Core/ObjectKinds.cs'
    s = load(name)
    s = replace_one(s, 'return IsTame(zdo) ? Settings.SimulateTames.Value : zdo.GetBool(PhantomSpawnedKey);', 'return IsTame(zdo) ? Settings.SimulateTames.Value && FarmSigns.Breeds(zdo.GetSector()) : FarmSigns.HasSpawner(zdo.GetSector()) && zdo.GetBool(PhantomSpawnedKey);')
    put(name, s)

    name = 'Core/ServerLoader.cs'
    s = load(name)
    s = replace_one(s, 'ZNet.instance != null && ZNet.instance.IsServer() && ZDOMan.instance != null &&', 'ZNet.instance != null && ZNet.instance.IsDedicated() && ZNet.instance.IsServer() && ZDOMan.instance != null &&')
    s = replace_one(s, 'Observers.All.Values.Count(o => o.On)', 'FarmSigns.Count')
    put(name, s)

    name = 'Settings.cs'
    s = load(name)
    s = replace_one(s, '"Simulate tames in loaded zones", false', '"Simulate tames in loaded zones", true')
    s = replace_one(s, '"Spawner areas", false', '"Spawner areas", true')
    s = replace_one(s, '"Creature spawners", "Spawner_imp_respawn"', '"Creature spawners", ""')
    s = replace_one(s, '"Empty-server window in minutes", 60', '"Empty-server window in minutes", 0')
    put(name, s)

    # Keep upstream references and compiler settings, but replace its packaging/deployment targets.
    # This project is intentionally named differently; namespace must stay QuanChunkLoader.
    s = load('QuanChunkLoader.csproj')
    s = regex_one(s, r'<Version>[^<]+</Version>', '<Version>0.1.1</Version>')
    if '<AssemblyName>' in s:
        s = regex_one(s, r'<AssemblyName>[^<]+</AssemblyName>', '<AssemblyName>FarmChunkServer</AssemblyName>')
    else:
        s = replace_one(s, '<Version>0.1.1</Version>', '<Version>0.1.1</Version>\n    <AssemblyName>FarmChunkServer</AssemblyName>')
    if '<RootNamespace>' not in s:
        s = replace_one(s, '<Version>0.1.1</Version>', '<Version>0.1.1</Version>\n    <RootNamespace>QuanChunkLoader</RootNamespace>')
    put('QuanChunkLoader.csproj', s)
    put('Directory.Build.targets', '''<Project>
  <Target Name="GeneratePluginInfo" BeforeTargets="CoreCompile">
    <PropertyGroup><PluginInfoFile>$(IntermediateOutputPath)PluginInfo.g.cs</PluginInfoFile></PropertyGroup>
    <WriteLinesToFile File="$(PluginInfoFile)" Lines="namespace QuanChunkLoader { internal static class PluginInfo { public const string Version = &quot;$(Version)&quot;%3B } }" Overwrite="true" WriteOnlyWhenDifferent="true" />
    <ItemGroup><Compile Include="$(PluginInfoFile)" /></ItemGroup>
  </Target>
</Project>
''')
    put('Core/FarmSigns.cs', (HERE / 'FarmSigns.cs').read_text(encoding='utf-8'))

    # Only now create the output. Preserve upstream license and notices.
    try:
        shutil.copytree(source, out, ignore=shutil.ignore_patterns('.git', 'bin', 'obj', 'dist', 'Local.props', '.vs', 'research'))
        for name, text in edits.items():
            (out / name).write_text(text, encoding='utf-8')
        shutil.copy2(HERE / 'README.md', out / 'README.FarmChunkServer.md')
    except Exception:
        if out.exists(): shutil.rmtree(out)
        raise
    print(f'Prepared {out}. Build separately; nothing was installed.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path, help='QuanChunkLoader checkout')
    parser.add_argument('output', type=Path, help='New output directory')
    args = parser.parse_args()
    try: prepare(args.source, args.output)
    except (OSError, ValueError) as e: parser.exit(1, f'Preparation failed: {e}\n')

if __name__ == '__main__': main()
