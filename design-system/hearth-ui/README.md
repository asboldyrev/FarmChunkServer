# Hearth UI 1.0.12 — FarmChunkClient integration

The designer delivery is `hearth-ui-1.0.12.tar.gz`, recorded in `origin.json`.
Hearth's original source of truth is **tokens.json**, with value-level provenance.
This folder currently contains its complete value-only projection, a generated
Unity-independent C# adapter, and the original-archive import/verification tool.
The full upstream delivery (including the original design document, web demo,
audits, screenshots and licences) is not yet vendored in this commit; import it
unchanged under `upstream/1.0.12` before considering the archive migration complete.

```sh
python3 design-system/hearth-ui/import_upstream.py /path/to/hearth-ui-1.0.12.tar.gz
python3 design-system/hearth-ui/import_upstream.py --check
git add design-system/hearth-ui/upstream/1.0.12 design-system/hearth-ui/origin.json
git commit -m "Vendor original Hearth UI 1.0.12 design delivery"
```

The importer verifies the archive SHA256 and original token hashes and compares
every value in the projection against the upstream source. No screenshots, JS,
CSS, web fonts or browser are loaded by Valheim. Only `HearthTokens.cs` is linked
into the native client assembly. The demo remains a design reference, not a game
runtime dependency. The upstream generator and designer documentation remain
authoritative when making future changes.

## Native integration contract

- Theme Day by default; Night is the alternative. Use semantic palette roles.
- Regular/Compact density changes spacing, row heights and control heights;
  never shrink the base type size to make Compact.
- Global interface scale defaults to 100%; configured range 75–200%.
- Panel alpha follows the theme by default (Day .94, Night .92); explicit
  overrides clamp to Day .94 and Night .50. Never fade disabled text.
- Surface 2 for floating panels, surface 1 for wells, surface 3 for data rows.
  Ochre frame and action; blue focus; success/warn/danger/neutral use their own roles.
- Display Forum; body Spectral; data PT Sans. Native installed-font lookup with
  game/Unity fallback is used initially; a native Unity font asset bundle is a
  separate deliverable, not a web view. Do not claim exact face parity on systems
  that lack those fonts.
- Default label language Auto follows Valheim. English, Russian and German mod
  label dictionaries; unknown languages use English labels. Names of creatures
  and items still come from the game localization and user farm names remain literal.
- Width ladder 320/420/560/720, base body 15, caption 12, window title 18, metric 21.
- Rows reserve an icon column only when a drawable icon exists in that section.
- Actual game test, contrast after Unity compositing, keyboard/controller behavior,
  and font parity must be verified separately; the web-demo audit is not a
  runtime acceptance test.

`generate_runtime.py --check` checks the checked-in C# projection. The code
integration is native Unity IMGUI; it does not depend on WebView, HTML, CSS, JS,
network font loading, or a browser. Original licence notices stay with any
original design assets; no fonts are bundled in the client DLL in this pass.

## Native font build
See [client/native-fonts/README.md](../../client/native-fonts/README.md).
`build_fonts.py` converts and merges the exact original OFL subsets, renames
reserved derivative font families, checks glyph coverage, then uses a matching
Unity Editor to produce native Font AssetBundles for the selected platform.
The standard CI pipeline has no Unity Editor/license, so it does not produce
these bundles. The mod uses installed fonts or native fallback if absent.
The runtime source snapshot is checked against the canonical SHA256 derived
from the actual original tokens.json, even when the archive has not yet been
imported.
