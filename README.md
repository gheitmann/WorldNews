# World News for MediaPortal 1.39

A clean-room AnyCPU news reader for MediaPortal 1. It reads RSS 2.0, RDF and
Atom feeds, supports OPML import and shows headline, description, source link
and an optional feed image.

## Features

- Multiple RSS/RDF/Atom feeds
- OPML import
- Configurable headline limit
- Combined headline list, sorted by publication date
- Detail pane with description, source URL and optional image
- Settings in `MediaPortal.xml` under the `WorldNews` section
- DefaultWideHD, Backdrop, Titan, Apollo and PureVisionHD skins included; a generic fallback covers all other installed skins (see `SKINNING.md`)

## Install

The release page provides an MPE1 (recommended) and a ZIP for manual installation.


1. Close MediaPortal.
2. Copy `Plugins\Windows\WorldNews.dll` to
   `<MediaPortal>\plugins\windows\WorldNews.dll`.
3. Copy `Skins\Backdrop\WorldNews.xml` to
   `<MediaPortal>\skin\Backdrop\WorldNews.xml`.
4. Enable **World News** in the MediaPortal plugins list and open it.
5. Open the plugin setup to add feeds or import an OPML file.

Default feeds are BBC World and heise online.

## Keys

- `OK` on a headline: show it in the detail pane
- `REC`: reload all feeds
- `MENU`: feed/settings dialog
- `INFO`: toggle images
- `BACK`: leave the window

## Build

```powershell
.\build.ps1 -MediaPortalPath "C:\Program Files\Team MediaPortal\MediaPortal"
```

Requires Windows, .NET Framework 4.x and MediaPortal 1.39.

## Scope

This is a functional news reader, not a pixel-identical port of the original
Micropolis WorldNews. Feedly/Google Reader synchronisation and the original
profile-sharing feature are not included in 1.0.0.

## Licence

GNU GPL v3. See `LICENSE`.
