# WorldPlaces for MediaPortal 1.39

Per-skin layout templates for all 26 selectable MediaPortal 1.39 skins are
included in `Skins\` (repository and ZIP). The MPE1 installs only the plugin
and its built-in catalog; skin files stay in the skin folders, so no layout is
copied into skins the user did not touch. The finished DefaultWideHD layout
with its media files (map slide-in, map status LED, webcam frame) is kept
separately in `extras\DefaultWideHD\`.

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
   "Hauptstädte Europa") with 39 free live webcams in 16 European capitals
   (Athens, Berlin, Budapest, Helsinki, Ljubljana, London, Madrid, Paris,
   Prague, Riga, Rome, San Marino, Stockholm, Valletta, Vienna, Zagreb). All
   entries point to free, directly usable image sources of city operators,
   tourism organisations, transport agencies or open-data services: Berlin
   (berlin.de), Vienna (Panomax), Paris (SkylineWebcams embed, webcam-hd.fr),
   Rome (Vedetta), London (TfL JamCam), Prague (worldcamera.net,
   SkylineWebcams), Athens, Madrid, Valletta and San Marino (SkylineWebcams),
   Stockholm (Trafikverket), Helsinki (Fintraffic Digitraffic), Riga
   (webcam.riga.lv), Ljubljana (DARS) and Zagreb (livecamcroatia.com). No
   entry uses the inofficial Windy image CDN; worldwide coverage comes from the
   optional Windy Webcams API source below. Each file is one catalog, so
   another region is only a new JSON file with this shape:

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

2. **Own lists** – add a title, place, country, coordinates, timezone and
   an image URL (local file or HTTP). The plugin downloads and caches the image.
   Own lists are named: `New list`, `Rename` and `Delete` in the settings manage
   them, and the list selector chooses the active one. "Copy to own" and
   "Copy all to own list" in the settings copy catalog entries into the active
   own list so they can be edited or removed individually.
3. **Generic JSON endpoint** – any own list can optionally merge entries from a
   JSON array (or an object with a `webcams` array) using this schema:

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
    "Views": 1200
  }
]
```

An optional API key is sent as `Authorization: Bearer <key>` and
`X-Api-Key: <key>`.

4. **Windy Webcams API (optional)** – the list entry `Windy Webcams
   (windy.com)` loads its webcams from the Windy Webcams API v3
   (`https://api.windy.com/webcams/api/v3/webcams`, the webcams.travel
   network, the largest curated webcam repository). It needs a free API key
   from https://api.windy.com/webcams (create a key in the Windy API key
   manager and paste it into *Windy API key* in the plugin configuration); the
   key is sent in the `x-windy-api-key` header and stored in MediaPortal.xml
   like the other settings. Optional filters: *Countries* takes up to ten ISO
   codes (for example `DE,AT,CH`; empty = worldwide) and *Limit* sets 1–50
   webcams per load (sorted by popularity).

   Free-tier rules of the provider: image URLs carry tokens that expire after
   about ten minutes, only the smaller image sizes are returned, and a visible
   courtesy line plus a link to the webcam detail page is required. The plugin
   therefore fetches the list again on every window open (and at most every
   nine minutes on the refresh timer, whatever `RefreshSeconds` says), uses the
   best image size the response contains (preview, full, thumbnail, icon) and
   keeps `https://www.windy.com/webcams/<id>` as the source URL of each entry.
   The status line and `#WorldPlaces.ListName` show `Webcams provided by
   windy.com` while this source is active. The key is not part of the package;
   without a key the list stays empty and the status line reports the missing
   key.

   The built-in catalog does not use this network: its entries are free direct
   image sources. Use the Windy source when you want a worldwide list without
   maintaining catalogs.

## Features

- Built-in read-only webcam catalogs (selectable in the settings; copy entries
  into an own list for editing).
- Named own lists: create, rename, delete and select them in the settings;
  each list has its own webcam entries and an optional JSON endpoint with its
  own API key.
- Manual webcam list with title, place, country, coordinates, timezone, image
  URL, source URL and views.
- View counter: with `Count views when an image is shown in the overlay`
  enabled (default), every opened webcam image in the overlay adds one view to
  that image. The counter is stored per image URL, survives reloads from a
  catalog or JSON endpoint, is shown and editable for every list (including
  the read-only catalogs) in the settings, and `Reset all views` sets all
  counters back to 0.
- Generic JSON source with optional API key.
- Optional Windy Webcams API source (free key, country filter, 1–50 webcams
  per load, refresh of the tokenized image URLs, Windy courtesy line as list
  name).
- Webcam image download and cache.
- OpenStreetMap map as a 3x3 tile grid (768x768 pixels) centered on the webcam
  with a marker pin on the position; seven zoom levels (10 to 16), cycled with
  the `Zoom` button or a click in the enlarged map overlay.
- Clicking the map in the window opens the full-screen overlay with the map.
- Webcam-local date/time using the configured Windows timezone.
- Webcam list and image view (List, Thumbnail panel, Filmstrip and Cover flow
  facade layouts; a single press on an entry opens the overlay).
- Full-screen overlay (`INFO` or a press on a list entry / thumbnail).
- Window IDs 7981 and 79810, so existing WorldPlaces skins keep working.
- Settings in MediaPortal Configuration (Plugins → World Places → Config) for
  the active list, webcams, view counter, JSON source, refresh and map.
- Favorites: the `Favoriten` / `Favorites` button (control 14; in 2.1.42–2.1.45
  skins favorites were on control 10, which 2.1.46 uses for search) adds or
  removes the selected webcam. Favorites are stored as the list `favorites.json` in the
  catalog folder (`Data\`, else `ProgramData\Team MediaPortal\MediaPortal\
  WorldPlaces\`) and appear as the read-only `Favoriten` / `Favorites` list in
  the catalog dialog and in the configuration. The button label follows the
  selection (`Zu Favoriten hinzufügen` / `Aus Favoriten entfernen`). Skins without
  control 14 keep favorites on control 10 via a plugin fallback.
- Search and filter (2.1.46): button 10 opens the search dialog (title, place,
  country, rating, no filter), button 12 restores the full list while a filter
  is active, and `#WorldPlaces.FilterStatus` / `#WorldPlaces.ListEmpty` report
  the filter state.
- Rating (control 11): opens the MediaPortal rating dialog (stars, 0–5); the
  value is stored per image URL in MediaPortal.xml and overrides the `Rating`
  of the list entry. In the configuration the field next to a webcam and the
  checkbox `Enable rating` switch the feature on or off; when it is off, the
  button disappears, no dialog opens and the rating part is dropped from the
  detail line (`Bewertung: 4, Aufrufe: 12`). `F9` / the action menu opens the
  dialog as well.
- Catalog switch in the window: the `Katalog...` / `Catalog...` button (control
  13) opens a dialog to switch between the favorites list, the built-in
  catalogs, the own lists and (when an API key is set) Windy Webcams without
  going back to MediaPortal Configuration; the active entry is marked. The
  choice is saved immediately and the list reloads.
- Status line and `#WorldPlaces.ListName` / `#WorldPlaces.ListCount` show the
  active list and its webcam count.

## Not included

- The original Micropolis webcam repository and its personal API key.
- A bundled catalogue of 50,000 webcams. The plugin is source-agnostic: it
  ships small curated catalogs and can pull the worldwide list at runtime from
  the Windy Webcams API with the user's own free key; a commercial Windy
  professional key (full list, 24 h tokens) is not required.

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
   pick a list (built-in catalog, own list, JSON endpoint or `Windy Webcams
   (windy.com)`; the Windy source needs the free API key in the same dialog).

## Keys

- `LEFT` / `RIGHT`: previous / next webcam
- `INFO`: full-screen overlay
- `REC`: refresh
- `F9` / action menu: rating dialog (when the rating is enabled)
- `OK` / `SELECT`: activate the focused action button; in the overlay it opens the enlarged map and in the map view it advances one zoom level
- `BACK`: leave the window or overlay; in the map view it first returns to the overlay's webcam image with the small map
- Click on the map in the window: open the enlarged map overlay
- Click / OK in the map overlay: one zoom level further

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
#WorldPlaces.LocationItemViews
#WorldPlaces.LocationItemRating
#WorldPlaces.LocationItemStats
#WorldPlaces.LocationItemCurrentImage
#WorldPlaces.LocationItemMapImage
#WorldPlaces.LocationItemSource
#WorldPlaces.LocationItemUpdated
#WorldPlaces.TranslationDate
#WorldPlaces.TranslationTime
#WorldPlaces.TranslationLocation
#WorldPlaces.TranslationLatitude
#WorldPlaces.TranslationLongitude
#WorldPlaces.TranslationFavorite
#WorldPlaces.TranslationFavorites
#WorldPlaces.FavoriteSelected
#WorldPlaces.FavoriteCount
#WorldPlaces.TranslationViews
#WorldPlaces.TranslationRating
#WorldPlaces.RatingEnabled
#WorldPlaces.CatalogOnRight
#WorldPlaces.FavoriteOnLeft
#WorldPlaces.TranslationSearch
#WorldPlaces.TranslationRestoreList
#WorldPlaces.FilterActive
#WorldPlaces.FilterStatus
#WorldPlaces.ListEmpty
#WorldPlaces.TranslationMap
#WorldPlaces.Count
#WorldPlaces.ListName
#WorldPlaces.ListCount
#WorldPlaces.ItemIndex
#WorldPlaces.ItemCount
#WorldPlaces.Status
#WorldPlaces.ViewMode
#WorldPlaces.ShowMap
#WorldPlaces.MapOn
#WorldPlaces.MapOff
#WorldPlaces.MapStatus
#WorldPlaces.ReportText
#WorldPlaces.FooterText
#WorldPlaces.MapZoom
#WorldPlaces.MapZoomStep
#WorldPlaces.ZoomFactor
#WorldPlaces.TranslationZoomFactor
#WorldPlaces.TranslationZoomMap
#WorldPlaces.OverlayImage
#WorldPlaces.OverlayMode
#WorldPlaces.OverlayZoom
#WorldPlaces.OverlayFooter
```

`#WorldPlaces.MapOn` / `#WorldPlaces.MapOff` are `true`/`false` flags for the
map state, `#WorldPlaces.TranslationMap` is the translated label ("Karte" /
"Map"). `#WorldPlaces.MapStatus` is the translated state label for the map
on/off button (control 3): "Karte ein" / "Karte aus", "Map on" / "Map off" and
the other MediaPortal languages. The same values are published as
`#WorldPlacesMapOn`, `#WorldPlacesMapOff` and `#WorldPlacesTranslationMap` for
skins that omit the dot in the property name.
`#WorldPlaces.MapZoom` is the active zoom level (10 to 16),
`#WorldPlaces.MapZoomStep` the step out of all levels ("3 / 7") and
`#WorldPlaces.TranslationZoomMap` the translated label for the map zoom
("Kartenzoom" / "Map zoom", in the MediaPortal languages). The former name
`#WorldPlaces.TranslationZoom` is still published as an alias.
`#WorldPlaces.ZoomFactor` is the translated current zoom factor with the level
("Zoom-Faktor 12x" / "Zoom factor 12x") and `#WorldPlaces.TranslationZoomFactor`
the translated prefix without the number ("Zoom-Faktor" / "Zoom factor").
`#WorldPlaces.ItemIndex` is the 1-based position of the selected webcam in the
active list, `#WorldPlaces.ItemCount` the number of entries in the active
(filtered) list while `#WorldPlaces.ListCount` always reports the full number of
webcams in the active list; together they show a counter such as `3/14`.
The overlay window shows `#WorldPlaces.OverlayImage` (the webcam image, or the
enlarged map after a click on the map); `#WorldPlaces.OverlayMode` is `webcam`
or `map`, `#WorldPlaces.OverlayZoom` the zoom text and
`#WorldPlaces.OverlayFooter` the footer line of the overlay.
Map data © OpenStreetMap contributors.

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

<!-- final-verification-screenshots -->
## Screenshots

Curated fullscreen screenshots from the MediaPortal 1.39 end-to-end verification (WorldPlaces, x64, 1920x1080, seeded test data):

| Skin | View | Screenshot |
| --- | --- | --- |
| Apollo | Interaction state | ![WorldPlaces - Apollo - Interaction state](docs/screenshots/x64-Apollo-interact-02.png) |
| Apollo | Main window | ![WorldPlaces - Apollo - Main window](docs/screenshots/x64-Apollo-main-01.png) |
| Ares | Interaction state | ![WorldPlaces - Ares - Interaction state](docs/screenshots/x64-Ares-interact-02.png) |
| Ares | Main window | ![WorldPlaces - Ares - Main window](docs/screenshots/x64-Ares-main-01.png) |
