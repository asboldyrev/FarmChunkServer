# FarmChunkServer 0.1.2 (experimental)

Independent server-only C# build experiment. No SteamCMD, Jotunn or upstream checkout required at build time. NuGet references are pinned but not yet verified by compilation. Source adapted from [QuanChunkLoader](https://github.com/Quanheim/QuanChunkLoader/tree/ce79780bdc29937e3ac788d23fa624e7d252111a) under MIT; original copyright and notices retained. No custom prefabs registered. No gameplay or vanilla-client tests yet. Do not deploy on a production world.

## Build

`dotnet build src/FarmChunkServer.csproj -c Release`

GitHub Actions will attempt the same build. Only FarmChunkServer.dll and license notices are intended for distribution. No game assemblies should be published.

## Usage

BepInEx 5 on a dedicated server. Ordinary signs: `[FARM]`, `[BREED]`, `[SPAWNER]` in one zone of 64 × 64 m each; MaxZones defaults to 4. Weather overrides not implemented. Empty-server clock extension defaults to off. Verify all functionality with a backup test world. Client-side despawn protection is unavailable in this server-only adaptation.

Previous 0.1.1 instructions and test plan are retained in docs/0.1.1.md for reference; their build and Jotunn instructions are superseded in this branch.
