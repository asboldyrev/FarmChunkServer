# Native font bundles (optional build output)

Do not add WOFF2 or browser resources to the runtime. Import the original
Hearth UI design archive, install `fonttools[woff]` / Brotli (e.g.
`python3 -m pip install fonttools brotli` in a virtualenv), and choose the
Unity Editor version matching Valheim's Player.log engine version.

```sh
python3 design-system/hearth-ui/build_fonts.py --check-glyphs
python3 design-system/hearth-ui/build_fonts.py --unity /path/to/Unity --target linux
python3 design-system/hearth-ui/build_fonts.py --unity /path/to/Unity --target windows
```

The build-time converter merges the designer's original subsets, validates
Latin/German/Cyrillic glyphs, and renames the derivative OFL font families
to avoid reserved names. Unity then imports the TTFs as native Font assets
and creates a platform-specific AssetBundle. Put the resulting
`hearth-fonts-linux` or `hearth-fonts-windows` (or macOS) beside
FarmChunkClient.dll. The packaging script includes any built bundles and
their OFL notices; the ordinary CI build without Unity Editor uses the
documented installed-font fallback. No fonts are downloaded during gameplay.

The Unity bundle build must be run and visually verified with the actual
Valheim engine. Do not distribute a mismatched bundle or claim font parity
until that check passes.
