# WorldNews for MediaPortal 1.39

## Original project

- Original repository: https://www.team-mediaportal.com/extensions/plugins/news-a-info/world-news
- Original author(s): Micropolis
- Licence: No licence information was published in the original extension listing; the MediaPortal 1.39 port is released under GNU GPL v3 (see LICENSE).
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

A clean-room AnyCPU RSS, RDF and Atom news reader for MediaPortal 1. It
supports multiple feeds, merged or per-feed views, images, OPML import/export
and keeps the original `#WorldNews.*` properties, so existing WorldNews skins
keep working.

## Features

- **RSS 2.0, RSS 1.0/RDF and Atom** feeds.
- **Multiple feeds** with a feed selection menu.
- **Merge feeds** on/off; per-feed mode shows one source at a time.
- **Feed metadata:** title, description, image and last update.
- **News list** with title, source and date/time.
- **Item view** with title, description, image, link, date/time and age.
- **RSS ticker property** `#WorldNews.NewsTicker` with all loaded headlines, initialized at startup from the configured feeds.
- **Images** on/off via `INFO`.
- **OPML import and export.**
- **View modes:** List, Compact, Images (published as a property for skins).
- **Auto-refresh** interval.
- **Window ID 7979**, so existing WorldNews skins keep working.
- **Settings** (`MENU`) for feeds, merge, images, refresh and view.

## Not included

- Feedly/Reader cloud synchronisation requires OAuth credentials and a
  provider-specific API; it is not part of this rebuild.
- The generic RSS/RDF/Atom support covers standard feeds and OPML.

## Install

The release page provides an MPE1 (recommended) and a ZIP for manual
installation.

1. Close MediaPortal.
2. Copy `Plugins\Windows\WorldNews.dll` to
   `<MediaPortal>\plugins\windows\WorldNews.dll`.
3. Use a skin that provides `WorldNews.xml` (Titan, DefaultWideHD and the
   other maintained MediaPortal 1.39 skins do; third-party skins can add their
   own layout using the control contract in `SKINNING.md`).
4. Enable **World News** in the MediaPortal plugins list and open it from the
   home or plugins menu.
5. Open `MENU` and add feeds or import an OPML file.

## Keys

- `LEFT` / `RIGHT`: previous / next feed
- `INFO`: toggle images
- `REC`: refresh feeds
- `MENU` / `CONTEXT MENU`: settings
- `OK` / `SELECT`: activate the focused action button
- `BACK`: leave the window

## Properties

Original properties:

```
#WorldNews.NewsTitle
#WorldNews.NewsDescription
#WorldNews.NewsDate
#WorldNews.NewsTime
#WorldNews.NewsImage
#WorldNews.NewsItemText
#WorldNews.NewsItemDate
#WorldNews.NewsItemTime
#WorldNews.NewsItemAgo
#WorldNews.NewsItemImage
```

Additional properties provided by this rebuild:

```
#WorldNews.NewsText
#WorldNews.NewsFrom
#WorldNews.NewsLink
#WorldNews.NewsItemDescription
#WorldNews.NewsItemLink
#WorldNews.NewsItemNumber
#WorldNews.NewsItemCount
#WorldNews.Count
#WorldNews.FeedCount
#WorldNews.ActiveFeed
#WorldNews.MergeNews
#WorldNews.ViewMode
#WorldNews.Status
#WorldNews.NewsTicker
#WorldNews.TranslationFeed
#WorldNews.TranslationMerge
#WorldNews.TranslationView
#WorldNews.TranslationRefresh
#WorldNews.FooterText
```

## Build

```powershell
.\build.ps1 -MediaPortalPath "C:\Program Files\Team MediaPortal\MediaPortal"
```

Requires Windows, .NET Framework 4.x and MediaPortal 1.39.

The build writes `dist\WorldNews-2.1.7-AnyCPU.zip` and
`dist\WorldNews-2.1.7.mpe1` plus SHA256 files.

## Version

- Package: `2.1.7` (the package ships only `Plugins\Windows\WorldNews.dll`,
  no `%Skin%` files; the window layouts are maintained in the skin projects)

## Scope

This is a clean-room implementation. It reads standard RSS/RDF/Atom feeds and
OPML files. It does not use Micropolis code or binaries and does not implement
Feedly/Reader cloud sync.

## Licence

GNU GPL v3. See `LICENSE`.

<!-- final-verification-screenshots -->
## Screenshots

Curated fullscreen screenshots from the MediaPortal 1.39 end-to-end verification (WorldNews, x64, 1920x1080, seeded test data):

| Skin | View | Screenshot |
| --- | --- | --- |
| Apollo | Interaction state | ![WorldNews - Apollo - Interaction state](docs/screenshots/x64-Apollo-interact-02.png) |
| Apollo | Main window | ![WorldNews - Apollo - Main window](docs/screenshots/x64-Apollo-main-01.png) |
| Ares | Interaction state | ![WorldNews - Ares - Interaction state](docs/screenshots/x64-Ares-interact-02.png) |
| Ares | Main window | ![WorldNews - Ares - Main window](docs/screenshots/x64-Ares-main-01.png) |
