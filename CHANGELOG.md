# Changelog

## 2.1.7 - 2026-12-26

- Window control id 50 is resolved explicitly: the plugin now uses the
  `listcontrol` with id 50 and hides the additional multi-view controls
  (`facadeview`, `thumbnailpanel`, `filmstrip`) that stock skin files declare
  under the same id. Fixes the `GUIFacadeControl cannot be converted to
  GUIListControl` load error on Apollo, Ares, Avalon, DefaultWideHD and Titan.

## 2.1.6 - 2026-12-25

- The package ships only `Plugins\Windows\WorldNews.dll`; all `%Skin%` entries
  were removed because the maintained skins own the `WorldNews.xml` layout.

## 2.1.5 - 2026-12-23

- Added per-skin layouts for all 26 selectable MediaPortal 1.39 skins and protected stock skin-local HTPC/plugin files.

## 2.1.0 – 2026-12-10

### Fixed

- Feeds are downloaded on a worker thread and published back to the UI thread
  with `GUIWindowManager.SendThreadCallback`. Previously the whole client froze
  while a feed host was slow or unreachable.
- HTTP requests now time out after 15 seconds instead of waiting for the
  operating system TCP timeout.
- GIF and Deflate compressed feeds are decoded automatically.

### Added

- Log line `WorldNews: loaded N item(s), X error(s), merge=..., activeFeed=...`
  for support requests.

### Changed

- The window opens immediately and shows `Lade Feeds...` / `Loading feeds...`
  until the first result arrives; a refresh keeps the previous list visible.
