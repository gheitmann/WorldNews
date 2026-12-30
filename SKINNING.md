# Skinning WorldNews

WorldNews uses one window:

- `WorldNews.xml` – window ID `7979`

The plugin publishes all data as `#WorldNews.*` properties, so a skin only has
to place a listcontrol, labels, images and the action buttons.

## Layouts

The WorldNews window layout is maintained by the skin projects, not by this
plugin repository or its packages. Titan, DefaultWideHD and the other
maintained MediaPortal 1.39 skins ship `WorldNews.xml`; third-party skins can
add their own layout using the control contract above.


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

`#WorldNews.NewsTicker` contains loaded headlines joined with `   |   `,
truncated to 2000 characters. Skin projects place it in a `fadelabel` above the
footer in their maintained `WorldNews.xml` layouts. A skin can bind any
`fadelabel` or `label` to it for an RSS ticker.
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

1. Copy the `WorldNews.xml` of a maintained skin into your skin folder.
2. Adjust positions, fonts and textures.
3. Keep the control IDs and types unchanged.
4. Do not change the window ID.

The maintained layouts do not depend on skin-specific WorldNews media.

## Loading behaviour

Feeds are fetched in the background. On open the window shows
`#WorldNews.Status` = `Lade Feeds...` / `Loading feeds...`; the news list,
`#WorldNews.NewsItem*` and `#WorldNews.NewsTicker` fill in when the download
finishes. A refresh triggered by `REC` or the refresh timer keeps the previous
list visible until new data arrives when at least one feed succeeds; if every
feed fails, the list is cleared and the labels blank out.
