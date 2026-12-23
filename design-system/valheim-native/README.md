# Valheim Native UI — v1.0.0 (experimental)

A reusable source-linked Unity interface library and one original theme.
The theme was created independently in warm earthy tones suited to Valheim.
The previous Hearth UI experiment remains in its Git history; its archive,
runtime code and import pipeline are not part of this active design.

## Architecture

- Design.cs: semantic tones, surface roles, typography roles and density metrics;
  ValheimDesign is the single current visual specification.
- Theme.cs: IUiTheme defines the palette, metrics, native art, fonts and window
  defaults. ValheimTheme is the only implementation; its 9-slice textures
  and marker are procedurally generated and its fonts reuse loaded game assets.
- Ui.cs: theme-driven native Canvas, panel, row, stack, text, buttons,
  icons, dividers, progress and scroll area. No BepInEx, Valheim or farm API.
- client/ClientUi.cs: composition root and config, chooses ValheimTheme directly.
- client/ClientLabels.cs and the view classes: FarmChunk-specific logic/text.

To add another design in the future, implement IUiTheme and pass it to Ui
in a host composition root. The current build has no alternate implementation,
stub adapter, discovery of other mods, theme picker, or unused external dependency.
No separate UI binary is shipped: the shared sources compile into each client.
The client owns the theme lifetime and each view owns its Canvas; game-owned
fonts/sprites are not destroyed. Future mods can source-link the library.

## Design rules

- Single dark warm palette (surface #25211B, well #171611, ink #F2E8D6,
  muted #C4B49A, accent #E5BC78, border #88704A).
- Window frame is the strongest outline; rows use subtle contrast rather than
  separate thick boxes; section headings and dividers separate information.
- Regular/Compact share 16 px body, 13 px captions, 22 px title; spacing,
  row/control height and icon dimensions vary by density.
- Panel alpha 94% default, minimum 80%; content remains opaque.
- Native TMP text, game-loaded font assets (try Cyrillic coverage). Layouts
  use wrapping and flexible rows. No third-party art or fonts are distributed.
- HUD is non-interactive; F2 is a native interactive window with scroll only
  when needed. Use existing game event routing, no second EventSystem.
- Maintain semantic text and status rather than conveying state only by color.
- No web runtime or archive import. Real game screenshots and input testing
  are required before considering the design visually approved.

The visual design and input behavior are preliminary until verified in Valheim.
