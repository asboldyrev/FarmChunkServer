# Build FarmChunkClient 0.8.0

Based on the public client 0.7.4. Uses ValheimModCore 0.2.1 release commit 7da3eec3c038f7e6332f8f7e0ba35b85ec2a7f5c. The original v1 RPC remains compatible; production data is an optional extension from FarmChunkServer 0.5.0.

With .NET SDK 8 and a sibling checkout of ValheimModCore at that commit:

```sh
dotnet run --project tests/StatsParser/StatsParser.csproj -c Release
dotnet restore client/FarmChunkClient.csproj --configfile src/NuGet.Config
dotnet build client/FarmChunkClient.csproj -c Release --no-restore
python3 client/package_mod.py
```

Output: client/dist/asboldyrev-FarmChunkClient-0.8.0.zip. Package contains client DLL only; Core and BepInEx are manifest dependencies. CI checks parser compatibility, production state rules, combined sign parsing, UI design metrics, compilation and package structure. The author reported successful in-game testing of 0.8.0 and the final HUD marker change. The release preparation changes documentation and packaging metadata, not runtime code. Exhaustive checks of station variants, mixed owner states, localization and large panel layouts remain outside automated coverage.
