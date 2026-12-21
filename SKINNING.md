# Skinning WorldNews

WorldNews uses one window:

- `WorldNews.xml` – window ID `7979`

The plugin publishes all data as `#WorldNews.*` properties, so a skin only has
to place a listcontrol, labels, images and the action buttons.

## Installation strategy

The MPE1 installs:

- polished files for **DefaultWideHD**, **Backdrop**, **Titan**, **Apollo** and
- **PureVisionHD 1080** (including the XMAS variant)
- a **generic fallback** via `GenericSkinFile` into every other installed skin,
  skipped for the skins above
- generic media assets into the fallback skins

The fallback files are installed with `NeverOverwrite`, so skin-specific files
always win. All included layouts use only `font10`, `font11`, `font12`,
`font14` and `font16`, which are present in all supported skins.

## Controls – WorldNews.xml (7979)

| ID | Type | Purpose |
| --- | --- | --- |
| 2 | `button` | feed/source menu |
| 3 | `button` | merge feeds on/off |
| 4 | `button` | cycle view mode |
| 9 | `button` | refresh feeds |
| 50 | `listcontrol` | news headlines |
| 6 | `textboxscrollup` | selected item description |
| 0 | `label` | any label bound to `#WorldNews.*` properties |
| 0 | `image` | feed image (`#WorldNews.NewsImage`) and item image (`#WorldNews.NewsItemImage`) |

The listcontrol uses `Label` for the headline, `Label2` for the feed name and
`Label3` for the date/time.

`#WorldNews.NewsTicker` contains all loaded headlines joined with `   |   `,
truncated to 2000 characters. The bundled skins place it in a `fadelabel` above
the footer. A skin can bind any `fadelabel` or `label` to it for an RSS ticker.
The ticker is loaded once at plugin startup from the configured feeds, so it can
also appear on Basic Home before the WorldNews window has been opened.

## Properties

Feed metadata:

```
#WorldNews.NewsTitle
#WorldNews.NewsDescription
#WorldNews.NewsDate
#WorldNews.NewsTime
#WorldNews.NewsImage
```

Selected item:

```
#WorldNews.NewsItemText
#WorldNews.NewsItemDescription
#WorldNews.NewsItemDate
#WorldNews.NewsItemTime
#WorldNews.NewsItemAgo
#WorldNews.NewsItemImage
#WorldNews.NewsItemLink
#WorldNews.NewsItemNumber
#WorldNews.NewsItemCount
#WorldNews.NewsText
#WorldNews.NewsFrom
#WorldNews.NewsLink
```

State and extras:

```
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

## Customising

1. Copy `Skins\Generic\WorldNews.xml` into your skin folder as
   `WorldNews.xml`.
2. Adjust positions, fonts and textures.
3. Keep the control IDs and types unchanged.
4. Do not change the window ID.

The included layout uses `black.png` as background and does not depend on
skin-specific WorldNews media.

## Loading behaviour

Feeds are fetched in the background. On open the window shows
`#WorldNews.Status` = `Lade Feeds...` / `Loading feeds...`; the news list,
`#WorldNews.NewsItem*` and `#WorldNews.NewsTicker` fill in when the download
finishes. A refresh triggered by `REC` or the refresh timer keeps the previous
list visible until new data arrives, so labels never blank out.
