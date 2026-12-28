# Skinning WorldPlaces

WorldPlaces uses two windows:

- `WorldPlaces.xml` – window ID `7981` (webcam list and image)
- `WorldPlacesOverlay.xml` – window ID `79810` (full-screen image overlay)

The plugin publishes all data as `#WorldPlaces.*` properties, so a skin only
has to place a listcontrol, labels, images and the action buttons.

## Installation strategy

The MPE1 installs the plugin DLL (`Plugins\Windows\WorldPlaces.dll`) and the
built-in catalog (`Plugins\Windows\Data\webcams-europe-capitals.json`) only.
It does not write any file into a skin folder: every skin ships or owns its
`WorldPlaces.xml` and `WorldPlacesOverlay.xml` (the first menu entry, control
2 "Ort...", opens the overlay of the chosen webcam right away). Templates for
all 26 selectable MediaPortal 1.39 skins are in `Skins\` in the repository and
the ZIP; aMPed templates import `aMPed.settings.xml`.


## Controls – WorldPlaces.xml (7981)

| ID | Type | Purpose |
| --- | --- | --- |
| 2 | `button` | webcam selection menu |
| 3 | `button` | toggle OpenStreetMap |
| 4 | `button` | cycle the facade layout (thumbnail panel, filmstrip, cover flow) |
| 5 | `button` | zoom the map one level further (levels 10 to 16, then back to 10) |
| 9 | `button` | refresh |
| 10 | `button` | search: opens the "Suchparameter" / "Search parameters" dialog (title, place, country, rating, no filter) |
| 11 | `button` | rating: opens the 0-5 rating dialog for the selected webcam (also `F9`) |
| 13 | `button` | catalog: opens the list selection dialog (built-in catalogs, own lists, Windy when an API key is set) |
| 50 | `facadeview` | webcam facade (thumbnail panel, filmstrip, cover flow) |
| 51 | `image` | map image (`#WorldPlaces.LocationItemMapImage`); clicking it opens the map overlay |
| 0 | `image` | webcam image (`#WorldPlaces.LocationItemCurrentImage`) |
| 0 | `label` | any label bound to `#WorldPlaces.*` properties |

Control 51 must keep the id `51` and the texture
`#WorldPlaces.LocationItemMapImage`; the plugin hit-tests clicks against the
rectangle of that control (position and size from the skin; visibility via
`<visible>`) and opens the full-screen map overview. The control can be an
`image` placed anywhere in the window, for example top right next to the webcam
image; only the id and the texture property matter. Control 5 can be any button
on the window; the plugin handles the zoom steps.

### Facade (control 50)

Use a `facadeview` with `listcontrol`, `thumbnailpanel`, `filmstrip` and
`coverflow` children, all with id 50. The plugin fills
`ThumbnailImage`/`IconImageBig` (thumbnail panel, filmstrip, coverflow) and
`IconImage` (plain list) with the downloaded webcam image, so the layouts show
previews instead of text only. The list control draws `IconImage` at
`itemWidth` x `itemHeight`; the shipped DefaultWideHD layouts use 62x44, the
row height still comes from the skin's `references.xml` (`textureHeight`).

The plugin switches the layout for button 4 / "Ansicht..." (List, Thumbnail
panel, Filmstrip, Cover flow) and remembers the last one. A single press or
click on an entry or thumbnail selects the webcam and opens the overlay. It
does **not** bind left/right to webcam switching: give every facade child
`<onleft>2</onleft>` (and `<onright>2</onright>`) so the user can leave the
facade and reach the buttons, like the original WorldPlaces skin did.

A plain `listcontrol` on id 50 (outside a facadeview) still works as view and
shows the title, the place line and the webcam thumbnail (set `itemWidth` and
`itemHeight` in the layout, e.g. 62x44).

## Controls – WorldPlacesOverlay.xml (79810)

| ID | Type | Purpose |
| --- | --- | --- |
| 10 | `fadelabel` | webcam title |
| 11 | `image` | webcam image or enlarged map (`#WorldPlaces.OverlayImage`) |
| 0 | `label` | place/country/date/time |

The overlay shows `#WorldPlaces.OverlayImage`. Normally that is the webcam
image; after a click on the map (or `OK`/Enter) it is the enlarged map
(`#WorldPlaces.OverlayMode` = `map`). OK or a click on the map advances one
zoom level; `BACK` in the map view returns to the webcam image first, and the
next `BACK` leaves the overlay. `#WorldPlaces.OverlayFooter` holds the
translated footer line.

An `image` control with id `51` is optional in the overlay layout: if the
overlay is showing the webcam image and the skin places the map there as well
(texture `#WorldPlaces.LocationItemMapImage`), a click on it switches the
overlay to the enlarged map view.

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
#WorldPlaces.TranslationSearch
#WorldPlaces.TranslationSearchParameters
#WorldPlaces.TranslationSearchTitle
#WorldPlaces.TranslationSearchPlace
#WorldPlaces.TranslationSearchCountry
#WorldPlaces.TranslationNoFilter
#WorldPlaces.FilterActive
#WorldPlaces.FilterField
#WorldPlaces.FilterText
#WorldPlaces.FilterStatus
```

## Rating overlay and restore button (2.1.27)

The rating dialog is an in-window overlay so a skin does not need a second
dialog file. It becomes visible while `#WorldPlaces.RatingDialogActive` is
`true`; the plugin fills `#WorldPlaces.RatingHeading` (e.g. `Bewertung: Rotes
Rathaus`) and the five textures `#WorldPlaces.RatingStar1` … `RatingStar5`
(`WorldPlaces_star_on.png` / `WorldPlaces_star_off.png` in the skin's `media`
folder), and puts the entries `0 / 5` … `5 / 5` plus `Ohne Bewertung` /
`No rating` into the list control.

The stars follow the entry highlighted in the rating list (0 / 5 shows no
star, 4 / 5 four stars, `Ohne Bewertung` none), not the stored value. Besides
the textures the plugin sets `#WorldPlaces.RatingStar1Visible` …
`RatingStar5Visible` (`true`/`false`) and `#WorldPlaces.RatingStarCount`
(`0` … `5`) on every selection change, so a skin can also use one static star
texture and gate each control:

```xml
<texture>star.png</texture>
<visible>string.equals(#WorldPlaces.RatingDialogActive,true)+string.equals(#WorldPlaces.RatingStar1Visible,true)</visible>
```

The DefaultWideHD layout in `extras\DefaultWideHD` uses this form with the
skin's own `star.png`; the other layouts keep the on/off textures.

Required controls (all visible only with
`string.equals(#WorldPlaces.RatingDialogActive,true)`):

| id | type | purpose |
|---|---|---|
| 70 | image | full-screen dim (`white.png`, `colordiffuse` `cc000000`) |
| 0 | image | optional opaque background panel behind heading, stars and list; the DefaultWideHD layouts place a `black.png` base and `context_background.png` (the catalog/select dialog background) at x 419, y 140, 1048x710, drawn after the dim and **before** the heading (a background control placed after the heading covers the heading text) |
| 71 | label | heading, label `#WorldPlaces.RatingHeading` |
| 61-65 | image | the five stars, texture `#WorldPlaces.RatingStar1` … `5` or any static texture plus `string.equals(#WorldPlaces.RatingStar1Visible,true)` … `RatingStar5Visible`; the shipped layouts use 40x40 at x 560/620/680/740/800, y 272 |
| 60 | listcontrol | the rating list, x 560, y 350, 800x400 |

While the dialog is open the plugin hides the facade layout (it sends `GUI_MSG_HIDDEN` to control 50; `GUIFacadeControl.Render` ignores the facade's own `Visible`). Detail labels and the webcam/map images also have to hide: MediaPortal renders labels from controls in front of the background panel above it, so give their `<visible>` condition the extra part `+!string.equals(#WorldPlaces.RatingDialogActive,true)` (all shipped layouts do).

The rating list is filled by the plugin; the skin provides fonts and colors
like for any listcontrol. Without control 60 the plugin falls back to the
standard `DialogSelect.xml` list (0 / 5 … 5 / 5, then No rating).

`#WorldPlaces.ListEmpty` is `true` while an active filter has no hits. Control
`12` (button, label `#WorldPlaces.TranslationRestoreList`, "Volle Liste
wiederherstellen" / "Restore full list") is shown only then
(`string.equals(#WorldPlaces.ListEmpty,true)`) and clears the filter on a
press; the plugin moves the focus onto it after a filter leaves the list
empty.

## Search and rating (2.1.26)

Button `10` ("`#WorldPlaces.TranslationSearch`", "Suche nach" / "Search by") is
the search button. The first press opens the dialog "Suchparameter" / "Search
parameters" with the entries Title, Place, Country, Rating and No filter. For
Title, Place and Country the MediaPortal virtual keyboard asks for the term; for
Rating the dialog lists "at least 1" … "at least 5". The filter applies to the
list that is currently shown (built-in catalog, own list or JSON endpoint) and
matches a case-insensitive substring. It stays active across a refresh (`REC`)
and is cleared when the window is opened from a menu; "No filter" or an empty
term clears it at once.

`#WorldPlaces.FilterActive` is `true`/`false`; `FilterField` and `FilterText`
name the parameter and the term; `FilterStatus` and `Status` read like
"Filter: Ort = Paris - 3 von 14 Webcams" / "Filter: Place = Paris - 3 of 14
webcams". `#WorldPlaces.ListCount` stays the number of entries in the list,
`#WorldPlaces.ItemCount` and `#WorldPlaces.Count` are the number of hits.

Button `11` ("`#WorldPlaces.TranslationRating`", "Bewertung" / "Rating") and
`F9` (keymap context menu / action menu) open the rating dialog for the selected
webcam: 5 … 0 stars plus "Ohne Bewertung" / "No rating", which drops the user's
rating again. The rating is stored per image URL (`ratings` in MediaPortal.xml,
the same key as `viewCounts`) and overrides the `Rating` value of the list or
JSON entry, so it works for the read-only catalogs as well.
`#WorldPlaces.LocationItemRating` shows the stored value in the detail block;
the list rows carry the place only (the rating suffix from 2.1.27 is gone
again). An own list keeps its own `Rating` field as the fallback.

All labels are properties in the MediaPortal languages (same tables as
`TranslationZoomMap`): `TranslationSearch`, `TranslationSearchParameters`,
`TranslationSearchTitle`, `TranslationSearchPlace`, `TranslationSearchCountry`,
`TranslationRating` and `TranslationNoFilter`.

The control ids 10, 11 and 13 are free in every shipped template; a skin
without them still has the features through `F9` (rating) — the search needs
the button, and the catalog switch is otherwise available in the configuration.

Button `13` ("`#WorldPlaces.TranslationCatalog`", "Katalog..." / "Catalog...")
opens the list selection dialog: all built-in catalogs, the own lists and —
when an API key is stored — `Windy Webcams (windy.com)`. The active entry is
marked "(aktiv)" / "(active)". Picking another entry stores the choice in
MediaPortal.xml (the same values the configuration dialog writes), resets an
active filter and reloads the window at once; the refresh interval follows the
new source (Windy is limited to nine minutes).

`#WorldPlaces.MapOn` / `#WorldPlaces.MapOff` are string properties with the
value `true` or `false` (whichever applies is `true`, the other one `false`)
and tell a skin whether the map is switched on or off. A bare
`<visible>#WorldPlaces.MapOn</visible>` does not work, because `<visible>` does
not turn a property string into a boolean. Compare the value instead:

```xml
<visible>string.equals(#WorldPlaces.MapOn,true)</visible>
<visible>string.equals(#WorldPlaces.MapOn,false)</visible>
<visible>string.equals(#WorldPlaces.MapOff,true)</visible>
```

The properties are updated when the window opens and whenever the map is
toggled, so the condition follows the state immediately.
`#WorldPlaces.TranslationMap` holds the translated word for the map ("Karte" /
"Map"). Both spellings exist: with dot (`#WorldPlaces.MapOn`) and without
(`#WorldPlacesMapOn`, `#WorldPlacesMapOff`, `#WorldPlacesTranslationMap`).

`#WorldPlaces.LocationItemCurrentImage` and
`#WorldPlaces.LocationItemMapImage` are local cached file paths. The plugin
downloads HTTP images and OpenStreetMap tiles into the temp cache.

`#WorldPlaces.MapStatus` is the translated state label for the map on/off
button (control 3): "Karte ein" / "Karte aus" when the map is shown and
"Map on" / "Map off" in the other MediaPortal languages. The skin templates
use it as the label of control 3.
`#WorldPlaces.TranslationZoomMap` holds the translated label for the map zoom
button (control 5; "Kartenzoom" / "Map zoom" and the other MediaPortal
languages). `#WorldPlaces.ZoomFactor` shows the current zoom factor with the
level ("Zoom-Faktor 12x" / "Zoom factor 12x") and
`#WorldPlaces.TranslationZoomFactor` the translated prefix without the number.
`#WorldPlaces.ItemIndex` is the 1-based position of the selected
webcam in the active list and `#WorldPlaces.ItemCount` the number of entries
(same value as `#WorldPlaces.ListCount`), so a label can show `3/14`.

`#WorldPlaces.LocationItemViews` is the local view counter of the selected
image. While counting is enabled in the settings (default), each opened webcam
image in the overlay adds one view; the property is refreshed immediately and
stays empty while the count is 0. The counters are kept in MediaPortal.xml per
image URL and can be edited or reset in the settings.

## Generic JSON source

If a JSON endpoint is configured, the plugin accepts a JSON array or an object
with a `webcams` array. Each object uses the same property names as the
settings model:

```
Title, Place, Country, Latitude, Longitude, Timezone, ImageUrl, SourceUrl,
Rating, Views, Updated
```

An optional API key is sent as `Authorization: Bearer <key>` and
`X-Api-Key: <key>`.

## Customising

1. Copy `Skins\Generic\WorldPlaces.xml` and `WorldPlacesOverlay.xml` into your
   skin folder.
2. Adjust positions, fonts and textures.
3. Keep the control IDs and types unchanged.
4. Do not change the window IDs.

The included layout uses `black.png` as background and does not depend on
skin-specific WorldPlaces media.

## Loading behaviour

Webcam images and map tiles are downloaded in the background. On open
`#WorldPlaces.Status` shows `Lade Webcams...` / `Loading webcams...`; the list,
`#WorldPlaces.LocationItemCurrentImage` and
`#WorldPlaces.LocationItemMapImage` fill in when the download finishes.
Afterwards `#WorldPlaces.Status` reads like `Hauptstädte Europa, 14 Webcams` /
`European Capitals, 14 webcams` (active list and count); `#WorldPlaces.ListName`
is the bare list name and `#WorldPlaces.ListCount` the number of webcams.
`LocationItem*` properties therefore become valid a moment after the window
opens, so a label bound to them should not require a value to render.
