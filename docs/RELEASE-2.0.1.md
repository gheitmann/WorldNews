# WorldNews 2.0.1

This release adds the missing RSS ticker property requested for skins.

## New

- `#WorldNews.NewsTicker` contains all loaded headlines joined with
  `   |   ` and truncated to 2000 characters.
- The bundled skins now show a ticker line above the footer in a `fadelabel`.
- The property is cleared when loading fails.
- `Tests/run-news-ticker-test.ps1` covers joining, empty lists and the length
  limit.

## Install

Use `WorldNews-2.0.1.mpe1` or the ZIP for manual installation.

## Notes

The ticker is a skin property; a custom skin can bind any `fadelabel` or
`label` to `#WorldNews.NewsTicker`.
