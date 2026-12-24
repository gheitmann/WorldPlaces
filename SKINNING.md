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
| 9 | `button` | refresh |
| 50 | `facadeview` | webcam facade (thumbnail panel, filmstrip, cover flow) |
| 0 | `image` | webcam image (`#WorldPlaces.LocationItemCurrentImage`) |
| 0 | `image` | map image (`#WorldPlaces.LocationItemMapImage`) |
| 0 | `label` | any label bound to `#WorldPlaces.*` properties |

### Facade (control 50)

Use a `facadeview` with `thumbnailpanel`, `filmstrip` and `coverflow` children,
all with id 50. The plugin fills `ThumbnailImage`/`IconImageBig` with the
downloaded webcam image, so the layouts show previews instead of text only.

The plugin switches the layout for button 4. It does **not** bind left/right to
webcam switching: give every facade child `<onleft>2</onleft>` (and
`<onright>2</onright>`) so the user can leave the facade and reach the buttons,
like the original WorldPlaces skin did.

A plain `listcontrol` on id 50 still works and shows titles only.

## Controls – WorldPlacesOverlay.xml (79810)

| ID | Type | Purpose |
| --- | --- | --- |
| 10 | `fadelabel` | webcam title |
| 11 | `image` | webcam image |
| 0 | `label` | place/country/date/time |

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

`#WorldPlaces.MapOn` / `#WorldPlaces.MapOff` are `true`/`false` flags whether
the map is switched on or off, so a skin can show the matching icon or label:
`<visible>#WorldPlaces.MapOn</visible>` / `<visible>#WorldPlaces.MapOff</visible>`.
`#WorldPlaces.TranslationMap` holds the translated word for the map ("Karte" /
"Map"). Both spellings exist: with dot (`#WorldPlaces.MapOn`) and without
(`#WorldPlacesMapOn`, `#WorldPlacesMapOff`, `#WorldPlacesTranslationMap`).

`#WorldPlaces.LocationItemCurrentImage` and
`#WorldPlaces.LocationItemMapImage` are local cached file paths. The plugin
downloads HTTP images and OpenStreetMap tiles into the temp cache.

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
