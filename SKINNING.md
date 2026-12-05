# Skinning WorldNews

The plugin loads `GUIGraphicsContext.Skin + "\WorldNews.xml"`. Every skin needs
that file; the plugin DLL itself is skin-independent.

## Installation strategy

The MPE1 installs:

- polished files for **DefaultWideHD**, **Backdrop**, **Titan**, **Apollo** and
  **PureVisionHD 1080** (including the XMAS variant)
- a **generic fallback** via `GenericSkinFile` into every other installed skin,
  skipped for the skins above
- generic media assets `WorldNews_panel.png` and `WorldNews_focus.png` into the
  fallback skins

The generic fallback uses `font12`; if a skin does not define it, MediaPortal
falls back to its built-in debug font. The fallback files are installed with
`NeverOverwrite`, so skin-specific files always win.

## Window ID

`3358`

## Controls

- `3` `listcontrol` – headline list
- `4` `label` – article title
- `5` `textboxscrollup` – article description/source
- `6` `image` – optional article image
- `7` `label` – status line

## Customising

1. Copy `Skins\Generic\WorldNews.xml` into your skin folder as `WorldNews.xml`.
2. Adjust positions, fonts and textures.
3. Keep the control IDs and types unchanged.
4. Do not rename the plugin window.

The generic XML references `WorldNews_panel.png` and `WorldNews_focus.png`; either
copy them from `Skins\Generic\Media` into the skin's `Media` folder or replace
the textures with skin-native ones.
