# Build FarmChunkClient 0.7.4

Based on the public client 0.7.3. Uses ValheimModCore 0.2.1 release commit 7da3eec3c038f7e6332f8f7e0ba35b85ec2a7f5c. The server and RPC protocol are unchanged.

With .NET SDK 8 and a sibling checkout of ValheimModCore at that commit:

```sh
dotnet run --project tests/StatsParser/StatsParser.csproj -c Release
dotnet restore client/FarmChunkClient.csproj --configfile src/NuGet.Config
dotnet build client/FarmChunkClient.csproj -c Release --no-restore
python3 client/package_mod.py
```

Output: client/dist/asboldyrev-FarmChunkClient-0.7.4.zip. Package contains client DLL only; Core and BepInEx are manifest dependencies. README references the previous screenshots pinned to their commit. CI checks parser compatibility, progress-layout comparison, design metrics, compilation and package structure. The author confirmed the client UI, farm panels, scroll behavior, map pins and server-reported taming progress in game. The release changes documentation and manifest website only; runtime source is unchanged from the tested experimental commit 9b6947e06cde8e1f6f4bed1e427d384fd2e885ac. Full game-version compatibility, all group transitions and edge cases remain outside automated coverage.
