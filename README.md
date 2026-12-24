# WorldPlaces for MediaPortal 1.39

Per-skin layout templates for all 26 selectable MediaPortal 1.39 skins are
included in `Skins\` (repository and ZIP). The MPE1 installs only the plugin
and its built-in catalog; skin files stay in the skin folders, so no layout is
copied into skins the user did not touch.

A clean-room AnyCPU webcam viewer for MediaPortal 1. It displays webcam images,
location data and OpenStreetMap map tiles, and keeps the original
`#WorldPlaces.*` properties, so existing WorldPlaces skins keep working.

## Data sources

The original WorldPlaces plugin used Micropolis's personal webcam repository
API key. That service is no longer a usable public data source, so this rebuild
uses three open, user-controlled sources:

1. **Built-in catalog** – the plugin ships curated JSON catalogs in
   `plugins\windows\Data\` and shows them as a selectable, read-only list. The
   first catalog is `webcams-europe-capitals.json` ("European Capitals" /
   "Hauptstädte Europa") with city webcams of European capitals (Berlin,
   Vienna, Paris, Rome, London). Each file is one catalog, so another region is
   only a new JSON file with this shape:

   ```json
   {
     "Name": "European Capitals",
     "NameDe": "Hauptstädte Europa",
     "Webcams": [ { "Title": "...", "Place": "...", "Country": "...",
                    "Latitude": 0.0, "Longitude": 0.0,
                    "Timezone": "W. Europe Standard Time",
                    "ImageUrl": "https://...", "SourceUrl": "https://..." } ]
   }
   ```

2. **Own list** – add a title, place, country, coordinates, timezone and
   an image URL (local file or HTTP). The plugin downloads and caches the image.
   "Copy to own" and "Copy all to own list" in the settings copy catalog
   entries into the own list so they can be edited or removed individually.
3. **Generic JSON endpoint** – optionally point the plugin at a JSON array
   (or an object with a `webcams` array) using this schema:

```json
[
  {
    "Title": "Harbour cam",
    "Place": "Hamburg",
    "Country": "Germany",
    "Latitude": 53.5438,
    "Longitude": 9.9850,
    "Timezone": "W. Europe Standard Time",
    "ImageUrl": "https://example.org/cam.jpg",
    "SourceUrl": "https://example.org/cam",
    "Rating": 4,
    "Views": 1200
  }
]
```

An optional API key is sent as `Authorization: Bearer <key>` and
`X-Api-Key: <key>`.

## Features

- Built-in read-only webcam catalogs (selectable in the settings; copy entries
  into the own list for editing).
- Manual webcam list with title, place, country, coordinates, timezone, image
  URL, source URL, rating and views.
- Generic JSON source with optional API key.
- Webcam image download and cache.
- OpenStreetMap map tile for webcams with coordinates.
- Webcam-local date/time using the configured Windows timezone.
- Webcam list and image view.
- Full-screen overlay (`INFO`).
- Window IDs 7981 and 79810, so existing WorldPlaces skins keep working.
- Settings in MediaPortal Configuration (Plugins → World Places → Config) for
  the active list, webcams, JSON source, refresh and map.
- Status line and `#WorldPlaces.ListName` / `#WorldPlaces.ListCount` show the
  active list and its webcam count.

## Not included

- The original Micropolis webcam repository and its personal API key.
- A bundled catalogue of 50,000 webcams. The plugin is source-agnostic: it
  ships small curated catalogs and the operator can supply own webcam URLs or
  a JSON endpoint.

## Install

The release page provides an MPE1 (recommended) and a ZIP for manual
installation.

1. Close MediaPortal.
2. Copy `Plugins\Windows\WorldPlaces.dll` to
   `<MediaPortal>\plugins\windows\WorldPlaces.dll` and the `Data` folder to
   `<MediaPortal>\plugins\windows\Data\`.
3. Copy the matching `Skins\<skin>\WorldPlaces.xml` and
   `WorldPlacesOverlay.xml` (or your skin's own `WorldPlaces.xml` and
   `WorldPlacesOverlay.xml`) to `<MediaPortal>\skin\<skin>\`.
4. Enable **World Places** in the MediaPortal plugins list and open it from the
   home or plugins menu.
5. Open **MediaPortal Configuration → Plugins → World Places → Config** and
   pick a list (built-in catalog, own list or JSON endpoint).

## Keys

- `LEFT` / `RIGHT`: previous / next webcam
- `INFO`: full-screen overlay
- `REC`: refresh
- `OK` / `SELECT`: activate the focused action button
- `BACK`: leave the window or overlay

## Properties

```
#WorldPlaces.LocationItemTitle
#WorldPlaces.LocationItemPlace
#WorldPlaces.LocationItemCountry
#WorldPlaces.LocationItemLatitude
#WorldPlaces.LocationItemLongitude
#WorldPlaces.LocationItemTimezone
#WorldPlaces.LocationItemDate
#WorldPlaces.LocationItemTime
#WorldPlaces.LocationItemRating
#WorldPlaces.LocationItemViews
#WorldPlaces.LocationItemCurrentImage
#WorldPlaces.LocationItemMapImage
#WorldPlaces.LocationItemSource
#WorldPlaces.LocationItemUpdated
#WorldPlaces.TranslationDate
#WorldPlaces.TranslationTime
#WorldPlaces.TranslationLocation
#WorldPlaces.TranslationLatitude
#WorldPlaces.TranslationLongitude
#WorldPlaces.TranslationRating
#WorldPlaces.TranslationViews
#WorldPlaces.TranslationMap
#WorldPlaces.Count
#WorldPlaces.ListName
#WorldPlaces.ListCount
#WorldPlaces.Status
#WorldPlaces.ViewMode
#WorldPlaces.ShowMap
#WorldPlaces.MapOn
#WorldPlaces.MapOff
#WorldPlaces.ReportText
#WorldPlaces.FooterText
```

`#WorldPlaces.MapOn` / `#WorldPlaces.MapOff` are `true`/`false` flags for the
map state, `#WorldPlaces.TranslationMap` is the translated label ("Karte" /
"Map"). The same values are published as `#WorldPlacesMapOn`,
`#WorldPlacesMapOff` and `#WorldPlacesTranslationMap` for skins that omit the
dot in the property name.

## Build

```powershell
.\build.ps1 -MediaPortalPath "C:\Program Files\Team MediaPortal\MediaPortal"
```

Requires Windows, .NET Framework 4.x and MediaPortal 1.39.

## Scope

This is a clean-room implementation. It does not use Micropolis code, binaries
or the personal webcam API key. It provides a source-agnostic webcam viewer:
manual entries, curated catalogs, a generic JSON endpoint and OpenStreetMap tiles.

## Licence

GNU GPL v3. See `LICENSE`.
