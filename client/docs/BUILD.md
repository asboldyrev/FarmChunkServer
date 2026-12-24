# Build FarmChunkClient 0.7.3

The release preserves the C# sources from experimental/client-0.7.3 (8cd46d6e23e77feb77f9f6ae2ea6bdbd814a1aad). The build uses ValheimModCore 0.1.2 commit a6dde6456e4517f2b9c47b2a8f6799f78fe9fe92, whose runtime sources match the public Core package.

With .NET SDK 8 and a sibling checkout of ValheimModCore at that commit:

```sh
dotnet run --project tests/StatsParser/StatsParser.csproj -c Release
dotnet restore client/FarmChunkClient.csproj --configfile src/NuGet.Config
dotnet build client/FarmChunkClient.csproj -c Release --no-restore
python3 client/package_mod.py
```

Output: client/dist/asboldyrev-FarmChunkClient-0.7.3.zip. The zip contains the client DLL only; Core and BepInEx are manifest dependencies. Screenshots are hosted separately in client/docs/screenshots on this release branch so the Thunderstore README can use absolute URLs.

GitHub Actions runs parser tests, compiles the client and validates the package. Real-game behavior is not covered by the automated tests.
