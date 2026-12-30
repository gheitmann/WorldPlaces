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
| 10 | `button` | search: opens the search/filter dialog (label `#WorldPlaces.TranslationSearch`) |
| 11 | `button` | rating dialog (label `#WorldPlaces.TranslationRating`); optional, hide it with `<visible>!string.equals(#WorldPlaces.RatingEnabled,false)</visible>` |
| 12 | `button` | restore the full list while a filter is active (label `#WorldPlaces.TranslationRestoreList`) |
| 13 | `button` | catalog: opens the list selection dialog (favorites, built-in catalogs, own lists, Windy when an API key is set) |
| 14 | `button` | favorites: adds or removes the selected webcam in the favorites list (label `#WorldPlaces.TranslationFavorite`); skins from 2.1.42–2.1.45 without control 14 keep favorites on button 10 via a plugin fallback |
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
`ThumbnailImage`/`IconImageBig` with the downloaded webcam image, so the
layouts show previews instead of text only.

The plugin switches the layout for button 4 / "Ansicht..." (List, Thumbnail
panel, Filmstrip, Cover flow) and remembers the last one. A single press or
click on an entry or thumbnail selects the webcam and opens the overlay. It
does **not** bind left/right to webcam switching: give every facade child
`<onleft>2</onleft>` (and `<onright>2</onright>`) so the user can leave the
facade and reach the buttons, like the original WorldPlaces skin did.

A plain `listcontrol` on id 50 (outside a facadeview) still works as view and
shows titles only.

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
#WorldPlaces.TranslationLocationMenu
#WorldPlaces.TranslationView
#WorldPlaces.TranslationRefresh
#WorldPlaces.TranslationLatitude
#WorldPlaces.TranslationLongitude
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
#WorldPlaces.TranslationFavorite
#WorldPlaces.TranslationFavorites
#WorldPlaces.FavoriteSelected
#WorldPlaces.FavoriteCount
```

## Favorites (2.1.42)

Button `14` (`#WorldPlaces.TranslationFavorite`) adds the selected webcam to the
favorites list or removes it; skins from 2.1.42–2.1.45 that have no control 14
keep favorites on button `10` through a plugin fallback (in those skins button
10 does not open search). `#WorldPlaces.TranslationFavorite` changes with
the selection: `Zu Favoriten hinzufügen` / `Aus Favoriten entfernen`
(`Add to favorites` / `Remove from favorites` in English, 34 MediaPortal
languages). The list is stored in `favorites.json` in the catalog folder and
appears in the catalog dialog (button `13`) and in the configuration as
`Favoriten` / `Favorites`. `#WorldPlaces.FavoriteSelected` is `true` while the
selected webcam is a favorite and `#WorldPlaces.FavoriteCount` contains the
number of favorites. `#WorldPlaces.ListCount` works as for every other list; an
empty favorites list shows a hint to add a webcam with the favorites button.
Search and filter (restored in 2.1.46) use button `10` (`#WorldPlaces.TranslationSearch`),
button `12` (`#WorldPlaces.TranslationRestoreList`) and the `#WorldPlaces.Filter*`
and `#WorldPlaces.ListEmpty` properties; button `11` opens the rating dialog.

Button `13` ("`#WorldPlaces.TranslationCatalog`", "Katalog..." / "Catalog...")
opens the list selection dialog: the favorites list, all built-in catalogs, the
own lists and — when an API key is stored — `Windy Webcams (windy.com)`. The
active entry is marked "(aktiv)" / "(active)". Picking another entry stores the
choice in MediaPortal.xml (the same values the configuration dialog writes)
and reloads the window at once; the refresh interval follows the new source
(Windy is limited to nine minutes).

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
`#WorldPlaces.TranslationLocationMenu`, `#WorldPlaces.TranslationView` and
`#WorldPlaces.TranslationRefresh` hold the labels for controls 2 ("Ort..." /
"Place..."), 4 ("Ansicht..." / "View...") and 9 ("Aktualisieren" / "Refresh")
in the MediaPortal languages. The shipped templates use these properties
instead of fixed text, so the button row follows the selected language.
`#WorldPlaces.TranslationZoomMap` holds the translated label for the map zoom
button (control 5; "Kartenzoom" / "Map zoom" and the other MediaPortal
languages). `#WorldPlaces.ZoomFactor` shows the current zoom factor with the
level ("Zoom-Faktor 12x" / "Zoom factor 12x") and
`#WorldPlaces.TranslationZoomFactor` the translated prefix without the number.
`#WorldPlaces.ItemIndex` is the 1-based position of the selected
webcam in the active list and `#WorldPlaces.ItemCount` the number of entries
in the active (filtered) list, while `#WorldPlaces.ListCount` is the full number
of webcams in the active list; so a label can show `3/14`.

`#WorldPlaces.LocationItemViews` is the local view counter of the selected
image. While counting is enabled in the settings (default), each opened webcam
image in the overlay adds one view; the property is refreshed immediately and
stays empty while the count is 0. The counters are kept in MediaPortal.xml per
image URL and can be edited or reset in the settings.

## Rating (2.1.43)

Button `11` (`#WorldPlaces.TranslationRating`) opens the rating dialog (window
ID 79811, `dialogRating.xml` of the active skin). `F9` / the action menu opens
it as well. The rating is stored per image URL in MediaPortal.xml (`ratings`,
same key as the view counters) and overrides the `Rating` value of the list or
JSON entry; 0 removes the user rating so the entry value applies again.
`#WorldPlaces.LocationItemRating` holds the effective value (`3`), empty for 0.
`#WorldPlaces.LocationItemStats` is the ready-made detail line
`Bewertung: 3, Aufrufe: 12` (`Rating: 3, Views: 12`) and contains the views
part only when the rating is switched off.

The setting `Enable rating (stars and rating dialog)` (default on) turns the
whole feature off: `#WorldPlaces.RatingEnabled` is then `false`, the plugin
does not open the dialog and the rating part is dropped from the stats line.
Hide button 11 with `<visible>!string.equals(#WorldPlaces.RatingEnabled,false)</visible>`.
`#WorldPlaces.CatalogOnRight` holds the navigation target for the catalog
button: `11` while the rating button is visible, `14` otherwise, so use it as
`<onright>#WorldPlaces.CatalogOnRight</onright>` on control 13.
`#WorldPlaces.FavoriteOnLeft` holds the navigation target for the favorites
button (`11` while rating is visible, `13` otherwise) for
`<onleft>#WorldPlaces.FavoriteOnLeft</onleft>` on control 14.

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

## Module name (2.1.44)

The main window, the overlay and the rating dialog return `World Places` as
their module name, so `#currentmodule` carries it while the plugin is open
(`GUIWindow` returns an empty string by default). Before 2.1.44 the rating
dialog logged `No translation found for id 179811` because MediaPortal
looked up `100000 + 79811` in the core language files.
