# Changelog

## 2.1.46 (private local build) - 2026-12-30

- Search and filter restored from 2.1.41 on top of 2.1.45: button 10 opens the search dialog
  (title, place, country, rating at least N, no filter), button 12 restores the full list, and
  `#WorldPlaces.Filter*`/`ListEmpty`/`ReportText` report the filter state. Search and rating use
  the same rating source (`EnableRating`/`RatingOverrides`).
- Favorites moved from button 10 to button 14; skins with the 2.1.41 layout (10 search, 11 rating,
  12 restore, 13 catalog) work unchanged. `Skins/Generic/WorldPlaces.xml` updated.
- Not published: no Git tag, no GitHub release, local build only.

## 2.1.45 - 2026-12-29

- Fixed empty facade entries after switching the view: `GUIFacadeControl.Clear()` in MediaPortal's core
  clears only the layout matching `CurrentLayout` and disposes the shared `_itemList`, while the other layout
  controls (`GUIListControl`, `GUIThumbnailPanel`, `GUIFilmstripControl`, `GUICoverFlow`) keep their own item
  lists; `GUIFacadeControl.Add()` appends every new item to all layouts. After a reload (refresh timer, refresh
  button, catalog switch) the inactive layouts therefore held the previous generation next to the new items,
  and the old items referenced cache images that had already been deleted on refresh. Switching to such a view
  showed empty entries until the next refresh cleared the now active layout.
- `WorldPlacesWindow.ClearItems()` now calls `Clear()` on `ListLayout`, `AlbumListLayout`, `PlayListLayout`,
  `ThumbnailLayout`, `FilmstripLayout` and `CoverFlowLayout` before `Facade.Clear()` (guarded, logs
  `WorldPlaces: could not clear facade layouts: <type>`). No skin change, no MediaPortal patch.
- The `WorldPlaces: facade items=... layout=...` log line now carries `layouts=list=..,thumbnail=..,filmstrip=..,coverflow=..`
  so the client log shows that every layout holds the same item count after a reload.
- Verified: csc build 2.1.45.0 (128,512 bytes, SHA-256 `6688c02a9c5a91057d7c64d2d268c36a3e56605a030712ec411944faa09fd61a`),
  reflection probe 2/2, `test_skin_tools.py` 61 checks 0 failures, `verify_mpe1.py` OK, MPE1 2.1.45
  (68,131 bytes, payload DLL hash identical to the build). Client check (reload + view switch, `layouts=`
  counts equal, screenshots) queued as gui-0005.

## 2.1.44 - 2026-12-29

- Rating dialog no longer logs `[Error] No translation found for id 179811`: `GUIDialogWindow` (`GUIInternalWindow.GetModuleName`) fills `#currentmodule` from the core language files with `100000 + window id`, and 179811 (79811) does not exist. `WorldPlacesRatingDialog` now overrides `GetModuleName()` and returns `World Places`.
- `WorldPlacesWindow` and `WorldPlacesOverlayWindow` override `GetModuleName()` the same way, so `#currentmodule` is `World Places` instead of an empty string while the plugin is open. No skin change needed.
- Verified: csc build 2.1.44.0 (127,488 bytes), reflection probe 3/3 (`GetModuleName` on all three window classes), `test_skin_tools.py` 61 checks 0 failures, `verify_mpe1.py` OK; client log check queued as gui-0004.

## 2.1.43 - 2026-12-29

- Rating restored as a configurable feature: rating dialog (`WorldPlacesRatingDialog`, window 79811), `ratings` map in MediaPortal.xml, per-entry `Rating` field, rating field and `Reset all ratings` in the settings dialog. Search and the filter logic stay removed. New switch `EnableRating` (default on); when off, the rating button is hidden, the dialog does not open and the rating part is dropped from the detail line.
- Rating is stored per image URL (`RatingOverrides`, same key as the view counters) and overrides the `Rating` of the list or JSON entry; 0 clears the user rating so the entry value applies again. New properties `#WorldPlaces.LocationItemRating`, `#WorldPlaces.LocationItemStats` (single detail line), `#WorldPlaces.RatingEnabled`, `#WorldPlaces.CatalogOnRight` and `#WorldPlaces.TranslationRating`.
- Button 11 (rating) is back in all 27 shipped skin layouts on the second button row; catalog button 13 uses `#WorldPlaces.CatalogOnRight` so navigation skips the hidden button when the rating is off. `F9` / the action menu opens the dialog again.
- Verified: csc build 2.1.43.0 (127,488 bytes), reflection probe 13/13 checks, skin layout linter 0 findings over 27 layouts, `test_skin_tools.py` 61 checks 0 failures, `verify_mpe1.py` OK.

## 2.1.42 - 2026-12-29

- Removed all search and rating code: the search dialog, filter logic and filter properties (`Filter*`, `ListEmpty`), the rating dialog (`WorldPlacesRatingDialog`), `ratings` persistence, rating overrides, rating UI in the settings dialog and the rating fields of the model are gone. The settings section no longer reads or writes `ratings`; old values stay untouched in MediaPortal.xml.
- New favorites button (control 10, `#WorldPlaces.TranslationFavorite`): adds the focused webcam in list, thumbnail, filmstrip or coverflow view, or removes it again when it already is a favorite. The button label switches between `Zu Favoriten hinzufügen` / `Aus Favoriten entfernen` (`Add to favorites` / `Remove from favorites`) in all 34 MediaPortal languages and is widened to 400 px in all 27 shipped layouts so the label is not clipped.
- Favorites are a normal catalog list `favorites.json` in the catalog folder (`Data\`, fallback `ProgramData\Team MediaPortal\MediaPortal\WorldPlaces\`), not MediaPortal.xml. The list appears as `Favoriten` / `Favorites` in the existing `Katalog...` / `Catalog...` dialog (control 13) and in the configuration; the catalog loader skips the file as an ordinary catalog and the list can be selected like any other list. `#WorldPlaces.FavoriteSelected`, `#WorldPlaces.FavoriteCount` and `#WorldPlaces.TranslationFavorites` are provided.
- All 27 shipped skin templates and `extras\DefaultWideHD\WorldPlaces.xml` drop the old search and rating buttons (the former ids 10 and 11), the restore-list button (id 12) and the rating labels; README and SKINNING.md describe the favorites workflow.
- Verified on the MediaPortal client: button toggle writes `favorites.json`, second press removes it, and the catalog dialog shows `Favorites (1)` and loads it (`WorldPlaces: list switched to catalog:favorites`, facade items=1).

## 2.1.41 - 2026-12-29

- Localization fix for the main button row in all 27 shipped skin layouts and in the plugin: the fixed German labels for controls 2 (`Ort...`), 4 (`Ansicht...`) and 9 (`Aktualisieren`) are replaced with the new translated properties `#WorldPlaces.TranslationLocationMenu`, `#WorldPlaces.TranslationView` and `#WorldPlaces.TranslationRefresh`. All three properties are provided for the 34 MediaPortal languages; English now shows `Place...`, `View...` and `Refresh` instead of German text. No layout geometry changed in this release.
- The plugin language flag now follows the selected MediaPortal language instead of the Windows UI language. On an English MediaPortal with a German Windows, the date/time, views, rating, report and dialog texts no longer show German (`Datum/Zeit`, `Aufrufe`) but English (`Date/Time`, `Views`).

## 2.1.40 - 2026-12-29

- Skin layout fix in all 27 shipped `Skins\<name>\WorldPlaces.xml`: the `Aktualisieren` refresh button (id 9) was 220 px wide and clipped its label on the right in the default button style (label width 220 px minus 2 x `textXOff`; the full label did not fit). The refresh button is now 260 px wide, and the following buttons zoom (id 5), search (id 10) and rating (id 11) moved right by 40 px each (posX 1040, 1270, 1500) to keep the 10 px gaps. No C# changes; the MPE1 only carries fresh version metadata, the corrected layouts are in the AnyCPU ZIP (`Skins\`).

## 2.1.39 - 2026-12-29

- Skin review fix: the aMPed and StreamedMP layouts (`Skins\aMPed\WorldPlaces.xml`, `Skins\aMPed\WorldPlacesOverlay.xml`, `Skins\StreamedMP\WorldPlaces.xml`, `Skins\StreamedMP\WorldPlacesOverlay.xml`) referenced fonts that those skins do not define in `fonts.xml` (`font10`, `font11`; also as list `font2`/`font3`), so MediaPortal silently used the default font instead. aMPed now uses its smallest defined font `font12`; StreamedMP uses its own `mediastream10` and `mediastream11` (same sizes as the former names). No C# changes; the MPE1 only carries fresh version metadata, the corrected layouts are in the AnyCPU ZIP (`Skins\`).

## 2.1.38 - 2026-12-29

- Rating dialog moved out of the main window into its own MediaPortal dialog window (`WorldPlacesRatingDialog`, window ID 79811), derived from the MediaPortal rating dialog and loading the stock `dialogRating.xml` of the active skin. MediaPortal renders the dialog layer after the main window, so the facade labels and thumbnails of `WorldPlaces.xml` stay below the dialog; an image control inside the same window can never cover them (2.1.33 to 2.1.37 tried that). No skin needs a plugin rating layout; all stock `dialogRating.xml` layouts are used unchanged.
- `Source/WorldPlacesRatingDialog.cs`: `GUIDialogSetRating` subclass with heading, webcam title and the stock plus/minus/OK buttons and star images (controls 10-12, 100-104); the playlist buttons 13-15 are hidden. Opens from button 11 and F9 via `DoModal`; OK applies the value, Back cancels. Rating 0 clears the personal rating (catalog value applies again). Without `dialogRating.xml` the plugin falls back to its built-in menu dialog. `SupportsDelayedLoad` is overridden to `false`: the `GUIDialogWindow` default true left the dialog skin unloaded and MediaPortal drew "Missing or invalid file" over the window (found by gui-0001).
- The rating-dialog controls (70 dim, 71 heading, 61-65 stars, 60 list) stay removed from all 27 shipped `WorldPlaces.xml` and `extras\DefaultWideHD`; there is no `WorldPlacesRating.xml` any more. `SKINNING.md` documents the dialog window.
- Dialog robustness: the plugin reloads the skin controls before every open (the first close disposes them) and inserts an opaque black full-screen image as first child of the dialog window, so the translucent dim image of a skin cannot let the WorldPlaces labels show through behind the dialog. The heading carries only the rating label, the webcam title stays in the title label. Skins whose `dialogRating.xml` references missing star textures (DefaultWideHD in MediaPortal 1.39 names `star_middle.png`/`starbad_middle.png` without shipping them) fall back to the selection dialog (`0 / 5` to `5 / 5`, `No rating`).

## 2.1.37 - 2026-12-28

- Rollback of the facade and rating-dialog changes from 2.1.34 to 2.1.36. The 2.1.33 behaviour is restored.
- `WorldPlacesWindow`: no longer sets `IconImage` on facade items and no longer hides the facade while the rating dialog is open (`HideControl`/`ShowControl` removed). Both changed how third-party skins rendered the list and the facade; the plain thumbnail/filmstrip/coverflow items match 2.1.33 again.
- All shipped skin layouts (`Skins\\*`) and `extras\\DefaultWideHD\\WorldPlaces.xml` are back at the 2.1.33 files (no rating-dialog background controls, no `RatingDialogActive` visibility conditions).
- Kept from 2.1.34/2.1.36: the settings dialog layout (full-width `Count views ...` checkbox, `Reset all views` / `Reset all ratings` on their own row, taller form) and list rows without the appended rating suffix (the rating stays in the detail block).

## 2.1.36 - 2026-12-28

- List rows no longer append the rating to the place label. The 2.1.27 suffix (`Berlin, Germany  -  3 / 5`) cluttered the row; the rating stays in the detail block (`#WorldPlaces.LocationItemRating`, `Bewertung: 3 / 5`).
- Webcam thumbnails in the plain list view: the plugin also sets the list item's `IconImage` (besides `ThumbnailImage`/`IconImageBig` for thumbnail panel, filmstrip and coverflow) and keeps it in sync when a new image arrives. A `listcontrol` draws it at `itemWidth` x `itemHeight`; both DefaultWideHD layouts use 62x44 (row height stays the skin's `textureHeight` from `references.xml`).
- `extras\DefaultWideHD\WorldPlaces.xml` syncs with the layout file sent by High_Five: map zoom label `#WorldPlaces.ZoomFactor`, rating detail with `/5`, restore-list button 12 in the action menu, 62x44 list icons, footer `INFO: Overlay   REC: Refresh`.
- Rating dialog overlay: MediaPortal drew the facade list labels and the detail block above the in-window dialog background. The plugin now sends `GUIControl.HideControl(GetID, 50)` when the dialog opens and `ShowControl` when it closes (`GUIFacadeControl` forwards the message to the layout; its own `Visible` is ignored by `Render`).
- All 27 skin layouts hide the detail labels (title, location, time, rating, webcam image, map) while the dialog is open via `+!string.equals(#WorldPlaces.RatingDialogActive,true)`.
- The rating dialog in that file failed because of two XML errors in the copy: the background control had `<visible>string.equals(#WorldPlaces.RatingDialogActive,true</visible>` (missing closing parenthesis, background never drawn) and the heading was `<label>-</label> #WorldPlaces.RatingHeading` (text outside the label, heading empty). Both fixed in the repository copy; the `black.png` base below `context_background.png` is active again so the background list cannot show through the rounded corners.

## 2.1.35 - 2026-12-28

- DefaultWideHD rating dialog: the background now uses the stock catalog background `context_background.png` at x 419, y 140, 1048x710 (the same control rect as `DialogSelect.xml`) on top of a `black.png` base of the same size. The previous `dialog_background.png` has much larger transparent margins (opaque frame only x 479..1409, y 206..755 at that rect), so the underlying webcam list stayed visible around it. The base closes the remaining transparent corners.
- The background controls stay **before** the heading (`#WorldPlaces.RatingHeading`), stars and rating list in `<controls>`; a background placed after the heading covers the title (`Bewertung: Rotes Rathaus` / `Rating: ...`), which is why the title was missing in the screenshot.
- Catalog background geometry (DefaultWideHD `DialogSelect.xml`, window 2000): image control x 419, y 140, 1048x710 with `context_background.png`; the visible blue frame is about x 442, y 161, 998x662 because the texture has a 12/11 px transparent margin.
- Both DefaultWideHD layouts (`Skins\\DefaultWideHD` and `extras\\DefaultWideHD`) updated; `SKINNING.md` documents the texture and order.

## 2.1.34 - 2026-12-28

- DefaultWideHD rating dialog: the layout now has an opaque background panel (`dialog_background.png`, control id 0, x 419, y 140, 1048x710, the size of the `Katalog / Liste wählen` select dialog) between the dim layer and the heading. Stars, heading and rating list no longer sit directly on the dimmed webcam list.
- Settings dialog: the `Count views when an image is shown in the overlay` checkbox is full width and on one line; the `Reset all views` / `Reset all ratings` buttons moved to the row below, the form grew by 34 pixels so the Windy fields stay visible.
- Both DefaultWideHD layouts (`Skins\DefaultWideHD` and `extras\DefaultWideHD`) carry the new background control; `SKINNING.md` documents it.

## 2.1.33 - 2026-12-28

- New translated label property `#WorldPlaces.ZoomFactor` with the current map zoom level, e.g. `Zoom-Faktor 12x` / `Zoom factor 12x` (34 MediaPortal languages). It is set when the window opens and refreshed on every zoom step, and it stays valid while the overlay shows the map.
- New translated prefix property `#WorldPlaces.TranslationZoomFactor` (`Zoom-Faktor` / `Zoom factor`) without the level, so a skin can compose its own text with `#WorldPlaces.MapZoom`.
- Existing properties are unchanged: `#WorldPlaces.MapZoom` (level 10 to 16), `#WorldPlaces.MapZoomStep` (`3 / 7`), `#WorldPlaces.OverlayZoom` (`Zoom 12`).

## 2.1.32 - 2026-12-28

- New `Katalog...` / `Catalog...` button (control 13) in the window: opens a selection dialog with all built-in catalogs, the configured own lists and (when an API key is set) `Windy Webcams (windy.com)`. The active entry is marked; choosing another entry stores the choice in MediaPortal.xml (same fields as the configuration dialog), clears an active filter, adjusts the refresh interval for Windy and reloads the list without leaving the window.
- New translated label property `#WorldPlaces.TranslationCatalog` (31 languages).
- Skin templates: all 27 layouts in `Skins\` and `extras\DefaultWideHD\WorldPlaces.xml` place button 13 below the button row and include it in the focus chain; `SKINNING.md` and README document the control.

## 2.1.31 - 2026-12-28

- Catalog `webcams-europe-capitals.json` switched to free direct image sources: all 27 entries that used the inofficial Windy image CDN (`images-webcams.windy.com`) were removed or replaced. The catalog now lists 39 webcams in 16 capitals: Athens, Berlin, Budapest, Helsinki, Ljubljana, London, Madrid, Paris, Prague, Riga, Rome, San Marino, Stockholm, Valletta, Vienna and Zagreb.
- New free sources in the catalog: Stockholm (Trafikverket inner-city cameras, 1280x720 to 1920x1080), Helsinki (Fintraffic Digitraffic Ruoholahti, Munkkiniemi, Pakila), Riga (webcam.riga.lv Ratslaukums), Ljubljana (DARS Šentvid and Povodje), Zagreb (livecamcroatia.com Ban Jelačić Square) and Budapest (BME Danube waterfront, 3840x2160). Vienna and Paris keep their existing free cameras.
- Capitals whose only source was the Windy network (Amsterdam, Belgrade, Bern, Brussels, Bucharest, Copenhagen, Dublin, Istanbul, Lisbon, Luxembourg, Monaco, Oslo, Podgorica, Sarajevo, Tallinn, Warsaw) were left out; the optional Windy Webcams API source from 2.1.30 covers them with a free API key.
- Catalog description and README updated; all 39 image URLs verified with the plugin user agent (HTTP 200, image/jpeg, 344x193 to 3840x2160, timestamps from the same night; only the two Panomax previews refresh on their own schedule).

## 2.1.30 - 2026-12-28

- New optional list source **Windy Webcams (windy.com)**: loads the list from the Windy Webcams API v3 (`/webcams/api/v3/webcams`, `x-windy-api-key` header) on every window open, so no catalog has to be maintained. Settings: API key (free key from api.windy.com), countries (up to ten ISO codes, empty = worldwide), limit 1–50, sorted by popularity.
- Entry mapping: title, city (region fallback), country, coordinates, best available image size (preview, full, thumbnail, icon), source URL `https://www.windy.com/webcams/<id>`; inactive webcams and entries without an image are skipped; API errors are shown in the status line.
- Free-tier handling: the list is re-fetched on every window open and at most every nine minutes on the refresh timer (tokens expire after about ten minutes); `#WorldPlaces.ListName` / status line show the required courtesy line `Webcams provided by windy.com`.
- Settings dialog: list entry `Windy Webcams (windy.com)`, fields for the Windy API key, countries and limit; dialog height adjusted.
- Verified: reflection probe ALL PASS (URL builder, JSON parser with sample payload, error payload, invalid JSON, settings normalization, missing key, live 401 from api.windy.com, settings dialog controls); portable client 1.39 loaded the plugin as 2.1.30.0 with `source=windy:Webcams provided by windy.com`, empty list and a clean error line for an invalid key, 0 exceptions; catalog source still loads 53 entries.

## 2.1.29 - 2026-12-28

- Catalog `webcams-europe-capitals.json` expanded from 14 webcams in 5 capitals (Berlin, Vienna, Paris, Rome, London) to **53 live webcams in 32 European capitals**: Amsterdam, Athens, Belgrade, Berlin, Bern, Brussels, Bucharest, Budapest, Copenhagen, Dublin, Helsinki, Istanbul, Lisbon, Ljubljana, London, Luxembourg, Madrid, Monaco, Oslo, Paris, Podgorica, Prague, Riga, Rome, San Marino, Sarajevo, Stockholm, Tallinn, Valletta, Vienna, Warsaw and Zagreb.
- Every capital has one live HD panorama (Windy webcam network, `current/full` 1280x720 to 1920x1080); landmark and inner-city cameras come from the sources already used or newly checked: Berlin (Rotes Rathaus, RBB), Vienna (Panomax Arsenal, Kronen Zeitung), Paris (Tour Eiffel, Saint-Germain-des-Pres, Seine Boulogne), Rome (Colosseo, Piazza Venezia), London (7 TfL cameras incl. Waterloo Bridge, Westminster Bridge, Kingsway), Prague (Prager Burg, Petrin, Wenzelsplatz, Altstadt), Athens (Akropolis, Syntagma), Madrid (Puerta del Sol, Calle de Alcala), Valletta (Grand Harbour) and San Marino (Altstadt).
- Removed the Vienna KFV camera (image showed mostly sky); the upper-city location is covered by the Vienna panorama.
- Fixed: `EnsureMap` could throw a `NullReferenceException` inside `HashSet<WebcamInfo>` when MediaPortal delivered an `ItemSelected` callback on a worker thread at the same time as the main thread requested a map (seen in the portable client right after loading the 53-entry catalog); the pending-map set is now guarded by a lock.
- All 53 image URLs were fetched with the plugin's user agent when the catalog was built: HTTP 200, `image/jpeg`, 344x193 to 1920x1080, timestamps from the same night (except the two Panomax previews, which update on their own schedule).

## 2.1.28 - 2026-12-28

- Rating dialog: the stars now follow the entry highlighted in the list (`0 / 5` shows no star, `4 / 5` four stars, `Ohne Bewertung` none) and update on every selection change. Besides `#WorldPlaces.RatingStar1` … `RatingStar5` the plugin sets `RatingStar1Visible` … `RatingStar5Visible` and `RatingStarCount`, so a layout with a static star texture (e.g. the DefaultWideHD `star.png`) can hide the unused stars with `string.equals(#WorldPlaces.RatingStar1Visible,true)`.
- Configuration: new button "Reset all ratings" clears the stored ratings and the rating fields of the own lists.
- `extras\DefaultWideHD\WorldPlaces.xml` uses `star.png` with the `RatingStarNVisible` conditions; `SKINNING.md` documents the properties.

## 2.1.27 - 2026-12-27

- Rating dialog: the current value is drawn as a row of five stars (40 px, centre distance 60 px, textures `WorldPlaces_star_on.png` / `WorldPlaces_star_off.png`), the list runs 0 / 5 to 5 / 5 and ends with "Ohne Bewertung" / "No rating"; the stored value is preselected. The dialog is an in-window overlay (controls 60-65, 70, 71) driven by `#WorldPlaces.RatingDialogActive`, `RatingHeading` and `RatingStar1` … `RatingStar5`; layouts without those controls fall back to the plain selection dialog in the new order.
- List rows: the rating is appended to the place label (`Berlin, Germany  -  3 / 5`) and the unused third label is cleared; it overlapped the place text on the same line in the 1.39 list controls.
- Search: the virtual keyboard no longer sets a caption line above its input box (the "Suche nach …" text stayed over the input field in DefaultWideHD).
- Search: with no hits a "Volle Liste wiederherstellen" / "Restore full list" button (control 12, `#WorldPlaces.TranslationRestoreList`, visible when `#WorldPlaces.ListEmpty` is `true`) clears the filter and returns to the facade.
- Skin templates: all 27 layouts in `Skins\` and `extras\DefaultWideHD\WorldPlaces.xml` contain the new controls and the two star textures (`Media\WorldPlaces_star_on.png`, `WorldPlaces_star_off.png`); `SKINNING.md` documents them.

## 2.1.26 - 2026-12-27

- Search in the GUI: new button `Suche nach` / `Search by` (control 10) opens the dialog `Suchparameter` / `Search parameters` with Title, Place, Country, Rating and No filter. For Title, Place and Country the MediaPortal virtual keyboard asks for the term; Rating offers "at least 1" to "at least 5". The filter applies to the active list (built-in catalog, own list or JSON endpoint), matches a case-insensitive substring and stays active across a refresh. The status line names the filter and the hit count (`Filter: Ort = Paris - 3 von 14 Webcams`).
- New properties `#WorldPlaces.FilterActive`, `FilterField`, `FilterText` and `FilterStatus`; `#WorldPlaces.ListCount` stays the number of entries of the list while `#WorldPlaces.ItemCount` and `#WorldPlaces.Count` count the hits.
- User rating 0-5 for a webcam: new button `Bewertung` / `Rating` (control 11) and `F9` (context/action menu) open a rating dialog (5 … 0 plus `Ohne Bewertung` / `No rating`). The rating is stored per image URL in MediaPortal.xml (`ratings`, same key as the view counters) and overrides the rating of the list or JSON entry, so it also works for the read-only catalogs. `#WorldPlaces.LocationItemRating` and the facade's third line show the stored value.
- New translated label properties `TranslationSearch`, `TranslationSearchParameters`, `TranslationSearchTitle`, `TranslationSearchPlace`, `TranslationSearchCountry`, `TranslationNoFilter`; `TranslationRating` now uses the same language table.
- Skin templates: all 26 per-skin layouts and the DefaultWideHD layout in `extras\DefaultWideHD` get the two buttons 10 and 11 (navigation chain updated); `SKINNING.md` documents controls, properties and storage.

## 2.1.25 - 2026-12-26

- The view selection dialog (`Ansicht...` / `View`) now hides the dialog button of the skin's `DialogSelect.xml` (control id 5) instead of only disabling it. Several skins label that control `IMDB` or `TMDB/IMDB`; a disabled button still drew its label below the list.

## 2.1.24 - 2026-12-26

- View counter: with `Count views when an image is shown in the overlay` on (default), opening a webcam image in the overlay adds one view to that image. The count is stored in MediaPortal.xml per image URL (`viewCounts`), so it survives a reload from a built-in catalog or a JSON endpoint; `#WorldPlaces.LocationItemViews` and the report text show the stored value.
- Settings: the `Views` field is editable for built-in catalogs as well and stores the counter for that image. New checkbox `Count views when an image is shown in the overlay` switches counting on or off, new button `Reset all views` sets every counter in all lists and catalogs to 0.

## 2.1.23 - 2026-12-26

- The view selection dialog (button `Ansicht...` / `View`) no longer enables the dialog button of the skin's `DialogSelect.xml`. In several skins that button (control id 5) belongs to the video dialogs and reads `IMDB` or `TMDB/IMDB`, so it appeared at the bottom of the view list.
- `BACK` from the overlay returns to the list entry that was selected before; the window no longer jumps back to the first webcam on the reload triggered by closing the overlay.
- New property `#WorldPlaces.MapStatus`: translated label for the map on/off button (control 3), "Karte ein" / "Karte aus" (`Map on` / `Map off`) in the MediaPortal languages. The skin templates use it as the label of control 3.

## 2.1.22 - 2026-12-25

- New properties `#WorldPlaces.ItemIndex` (1-based position of the selected webcam) and `#WorldPlaces.ItemCount` (number of entries in the active list); together they show a counter such as `3/14`.
- `#WorldPlaces.TranslationZoom` renamed to `#WorldPlaces.TranslationZoomMap` and translated for the MediaPortal languages (`Kartenzoom`, `Map zoom`, ...). The old name stays as an alias for existing skins; the skin templates use the new property.

## 2.1.21 - 2026-12-24

- The enlarged map view is now operable with a remote control: `OK`/Enter opens the map from the overlay's webcam image and advances one zoom level per press in the map view. A zoom step requested while the previous tiles are still loading is fetched as soon as the running download finishes instead of being dropped.
- `BACK`/`ESC` in the enlarged map view now returns to the overlay's webcam image with the small map first; only the next `BACK` leaves the overlay. Footer text updated (`BACK: small map`).

## 2.1.20 - 2026-12-24

- Skin templates: the status label used id `5`, the same id as the `Zoom` button (control 5), so keyboard focus navigation to the zoom button (for example right arrow from `Refresh`) hit the label instead and did not move. The status label is now id `8` in all 26 `WorldPlaces.xml` templates.

## 2.1.19 - 2026-12-24

- Clicking the map (control 51) in the overlay window now really switches to the enlarged map; a click in map view zooms one level further. MediaPortal deinitialises the main window when the overlay window (79810) is activated, which cleared the reference to it and dropped running map downloads, so the overlay had nothing to act on. The window state (selected webcam, settings, map downloads) now stays alive while the overlay is shown.
- A zoom step keeps the previous map image on screen until the new tiles are composed instead of blanking the map and the overlay image in the meantime.

## 2.1.18 - 2026-12-24

- Clicking the map image (control 51) in the WorldPlaces window now opens the map overlay for real. `GUIImage.CanFocus()` is false, so `GUIControl.HitTest()` never reported a hit for the photo control and the click was swallowed; the window now tests the rectangle of control 51 directly. The same applies to an optional map control (id 51) in the overlay window: clicking it switches the overlay from the webcam image to the enlarged map.
- `SKINNING.md`: how to place the map (id `51`, or a `Zoom` button id `5`) and what a click does in the window and in the overlay.

## 2.1.17 - 2026-12-24

- New "List" facade layout for larger collections: the facade templates now include a `listcontrol` child (id 50) next to thumbnail panel, filmstrip and cover flow. "Ansicht..." / the view button cycles List, Thumbnail panel, Filmstrip and Cover flow; the chosen layout is remembered as before.
- A single press or click on a list entry or facade thumb now selects the webcam and opens the full-screen overlay right away (previously a double click was needed). INFO still opens the overlay from anywhere in the window.
- Skin templates updated for all 26 selectable skins (list view child added).

## 2.1.16 - 2026-12-24

- Multiple own lists: named lists can be created, renamed and deleted in the settings (`New list`, `Rename`, `Delete`) and selected as the active list in the list selector as before. Each own list keeps its own webcams plus an optional JSON endpoint with its own API key. Existing configurations are migrated automatically: the previous own list and JSON endpoint become the first own list.
- Map: the map image is a 3x3 OpenStreetMap tile grid (768x768 pixels) centered on the webcam, with a marker pin on the exact position. The new `Zoom` button (control 5) advances one zoom level per press (levels 10 to 16, then back to 10); maps are cached per coordinate and zoom level.
- Clicking the map in the window opens the full-screen overlay with the enlarged map. In that map view, OK or a click advances one zoom level; BACK returns.
- New properties: `#WorldPlaces.MapZoom`, `#WorldPlaces.MapZoomStep`, `#WorldPlaces.TranslationZoom`, `#WorldPlaces.OverlayImage`, `#WorldPlaces.OverlayMode`, `#WorldPlaces.OverlayZoom` and `#WorldPlaces.OverlayFooter`.
- Skin templates: the map image is control 51 (so the click can be detected), the new `Zoom` button is control 5, and the overlay shows `#WorldPlaces.OverlayImage` and `#WorldPlaces.OverlayFooter` (webcam image and map view share the window).
- Map tiles are downloaded from `tile.openstreetmap.de`; one of the DNS addresses of that host did not answer through .NET, so the client resolves the host once, uses a working address with the Host header and enables TLS 1.2 explicitly.

## 2.1.15 - 2026-12-24

- The "Timezone ID" field in the settings is a drop-down with all Windows time zones installed on the machine (plus an empty entry). The ID can still be typed or pasted; existing values from older configurations are kept as they are.

## 2.1.14 - 2026-12-24

- Webcam images and map tiles are downloaded in parallel (up to eight requests at once) and the facade is refreshed once per batch instead of once per arriving picture, so the facades no longer flicker while the images load. The visible webcam still updates as soon as its own picture is there.
- Choosing a location from the "Ort..." menu opens the full-screen overlay of that webcam right away.
- Map state properties for skins: `#WorldPlaces.MapOn` and `#WorldPlaces.MapOff` (`true`/`false`) and `#WorldPlaces.TranslationMap` ("Karte"/"Map"), also published without the dot as `#WorldPlacesMapOn`, `#WorldPlacesMapOff` and `#WorldPlacesTranslationMap`.
- The MPE1 installs only the plugin and its built-in catalog. Skin layouts are no longer copied into skin folders; skins ship their own `WorldPlaces.xml` and `WorldPlacesOverlay.xml` (templates for all 26 selectable skins remain in the repository and ZIP).

## 2.1.13 - 2026-12-24

- Settings are opened only in MediaPortal Configuration (Plugins → World Places → Config) again. MENU/F9 inside the running MediaPortal no longer opens the settings dialog; the window is driven by remote control only and the footer no longer mentions MENU. The always-on-top guard also applies when the dialog is opened from MediaPortal Configuration while MediaPortal runs.
- The map tile of the visible webcam is downloaded on its own and appears as soon as the tile is there: toggling the map no longer reloads the whole list and all images first, and selecting another webcam starts its map right away. Media downloads start with the visible webcam instead of the first entry of the list.

## 2.1.12 - 2026-12-23

- The settings dialog opened with MENU/F9 is now usable while MediaPortal runs with "Always on top": the render loop re-activated the MediaPortal window on every idle pass and took the focus back from the dialog. That behaviour is suspended for the dialog and restored afterwards; the dialog focuses the webcam list.
- Webcam images are refreshed for real. Pictures were cached once and reused forever; each refresh (setting "Refresh (seconds)", default 300, 0 = off) and each window start now download fresh images while the previous ones stay visible. REC or the refresh button updates immediately.

## 2.1.11 - 2026-12-23

- The webcam list is shown as soon as the entries are read; webcam images and map tiles are downloaded afterwards and appear as they arrive. A slow or unreachable image host no longer leaves the window empty. Downloads bypass proxy auto-detection (WPAD), which could stall requests for minutes.
- The settings dialog opened with MENU/F9 now takes the keyboard focus from MediaPortal.

## 2.1.10 - 2026-12-23

- Added built-in webcam catalogs. The package ships `Data\webcams-europe-capitals.json` ("European Capitals" / "Hauptstädte Europa", pilot with Berlin, Vienna, Paris, Rome and London). Catalogs are read-only; the settings offer "Copy to own" and "Copy all to own list".
- The settings have a list selector: built-in catalog, own list or JSON endpoint. Existing configurations keep their previous source (own entries, or own entries plus endpoint when an endpoint was set).
- `#WorldPlaces.Status` now shows the active list and its webcam count (for example "Hauptstädte Europa, 14 Webcams"); new properties `#WorldPlaces.ListName` and `#WorldPlaces.ListCount`.

## 2.1.9 - 2026-12-23

- Added per-skin layouts for all 26 selectable MediaPortal 1.39 skins and protected stock skin-local HTPC/plugin files.

## 2.1.5 – 2026-12-10

### Fixed

- A double click on a cover opens the full screen overlay in Cover Flow as well.
  `GUICoverFlow.OnAction` only passes mouse clicks on its scrollbar to the
  window, so MediaPortal never sent `GUI_MSG_CLICKED` for a card and the
  double click detector never ran in that layout. The window now takes the
  click itself when it hits the facade in Cover Flow, after the base class
  moved the focus, and runs the same 700 ms detector used by the other layouts.

## 2.1.4 – 2026-12-10

### Added

- The facade layout is remembered: `facadeLayout` is stored in the plugin
  settings and restored in `OnPageLoad`, so the window opens with the view the
  user picked last time (thumbnail panel, filmstrip or cover flow).
- After opening and after every layout change the facade gets the focus and a
  valid item is selected, so filmstrip and cover flow answer the arrow keys
  immediately.

## 2.1.3 – 2026-12-10

### Fixed

- The facade gets the focus after the first load. The webcams arrive on a worker
  thread, so `<defaultcontrol>` could not be honoured while the facade was still
  empty; the plugin now moves the focus to control 50 once the items exist (first
  load of the page only, a refresh keeps the focus where it is).
- The header label had id 4 in every shipped skin, the same id as the "Ansicht"
  button. The header is now id 6, so focusing the view button no longer resolves
  to a label.

### Changed

- Shipped skins use `<defaultcontrol>50</defaultcontrol>`: opening WorldPlaces
  selects the first webcam straight away.

## 2.1.2 – 2026-12-10

### Added

- Button 4 ("Ansicht") opens a dialog with the facade layouts the skin actually
  provides (thumbnail panel, filmstrip, cover flow) instead of cycling.
- Double click on a facade tile opens the full screen overlay; INFO/F3 is no
  longer required (it keeps working).

### Notes

- Skins without a facade keep the old Images/List/Map behaviour.
- The collapsing action menu is skin-side; see `docs/RELEASE-2.1.2.md` for the
  two XML options.

## 2.1.1 – 2026-12-10

Based on catavolt's skin review.

### Changed

- Control 50 is a `facadeview` in all shipped skins: thumbnail panel, filmstrip
  and cover flow instead of a text-only `listcontrol`.
- Facade items carry the downloaded webcam image as `ThumbnailImage` and
  `IconImageBig`.
- Button 4 cycles the facade layout when the skin provides a facade.
- Left/right no longer switch the webcam. They stay free for skin navigation, so
  `<onleft>2</onleft>` moves the focus from the facade to the buttons, like the
  original plugin.

### Notes

- A `listcontrol` on control 50 still works, but shows titles only.
- `ChangeWebcam` was removed with the left/right binding.
## 2.1.0 – 2026-12-10

### Fixed

- Webcam images and OpenStreetMap tiles are downloaded on a worker thread and
  published back to the UI thread with `GUIWindowManager.SendThreadCallback`.
  Previously the client froze while a webcam host was slow or unreachable.
- HTTP requests now time out after 15 seconds instead of waiting for the
  operating system TCP timeout.
- A load that is still running when the window closes no longer touches the
  destroyed window.

### Added

- Log line `WorldPlaces: loaded N webcam(s), X error(s), source=...` for
  support requests.
- `packaging/mpe1.json` and `tools/build_mpe1.py` / `tools/verify_mpe1.py`, so
  the package is built from the repository like the other plugins.

### Changed

- The window opens immediately and shows `Lade Webcams...` /
  `Loading webcams...` until the first result arrives.
