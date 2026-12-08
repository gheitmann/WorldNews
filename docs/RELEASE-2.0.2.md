# WorldNews 2.0.2

Fix for German umlauts in feed titles and descriptions.

## Cause

`WebClient.DownloadString` decoded some feeds with the wrong code page before
the XML parser saw the bytes. A feed declared as ISO-8859-1 could therefore
arrive as `GrÃ¼ÃŸe` instead of `Grüße`.

## Fix

Feeds are downloaded as bytes and parsed directly with `XDocument.Load`. The
XML parser now honours the BOM and the encoding declaration of each feed.
Both Latin-1 and UTF-8 fixtures keep their umlauts.

## Verified

- `WorldNews.dll` 2.0.2.0, MSIL/AnyCPU.
- Ticker test: 8/8 PASS, including Latin-1 and UTF-8 umlaut fixtures.
- Live feeds (BBC/heise) still load.
- MPE1: 10/10 files, install/uninstall PASS.

## Install

Use `WorldNews-2.0.2.mpe1` or the ZIP. Back up MediaPortal before installing.
