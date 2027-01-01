# 0.5.0 experimental
- Accept one combined TAME+BREED sign, retaining the existing animal eligibility and independent simulation flags.
- Add a backward-compatible optional production statistics extension for FARM sectors with grouped states, counts and readable quantities.
- No changes to fuel, production rates, creature despawn rules or world-save schema.
- Author reported successful in-game testing of this update with FarmChunkClient 0.8.0.

# 0.4.0 experimental
- Add named, combinable TAME signs for persistent creatures whose vanilla taming timer has already started; normal feeding, timing and ownership remain unchanged.
- Add read-only F2 taming progress, grouped by prefab and percentage, with backward-compatible optional RPC data and parser tests.
- Preserve 0.3.1 icon alignment and existing server/client behavior; no general creature despawn immunity.

# 0.3.0 experimental
- Sort both lists; localized names and optional icons; folding and panel position.
- Optional unsaved large-map centre markers.
- Named signs and compatible optional names field.
- r2modman local package; no farm simulation changes.

# 0.2.0 experimental
- Optional read-only server/client stats protocol and F2 side panel.
- Client works independently; no repeated discovery on unsupported servers.
- Dark opaque map information cards by default.
- No changes to farm simulation.

# 0.1.3 experimental
- Enable only surtling geysers alongside greydwarf nests in SPAWNER zones.
- Cache sign IDs with periodic reconciliation.
- Add configurable periodic summaries and per-zone prefab object counts.
- Remove unused config bindings; disable drop protection by default for new configs.
- Preserve 0.1.2 branch for rollback.

# Changelog

## 0.1.2 (experimental)
- Vendor necessary MIT server source; replace observer registration with vanilla sign discovery.
- Remove Jotunn and custom pieces from build.
- Attempt NuGet-only compilation.
- No gameplay validation yet.

