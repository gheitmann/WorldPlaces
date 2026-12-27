# WorldPlaces 2.1.26

Search in the GUI and an active user rating, both requested in the conversation.

## Search

- New button **"Suche nach" / "Search by"** (control id `10`, label
  `#WorldPlaces.TranslationSearch`).
- First press opens the dialog **"Suchparameter" / "Search parameters"** with
  Title, Place, Country, Rating and No filter.
  - Title, Place and Country: the MediaPortal virtual keyboard asks for the
    term (prefilled with the active term when the same parameter is searched
    again). An empty term clears the filter.
  - Rating: list "at least 1" … "at least 5" plus No filter; matches the
    effective rating of an entry (stored user rating first, then the value from
    the list or JSON entry).
- The filter applies to the active list (built-in catalog, own list or JSON
  endpoint), matches a case-insensitive substring, and stays active across a
  refresh (`REC`) and while the overlay is open. It resets when the window is
  opened from a menu.
- Status and counters: `#WorldPlaces.FilterActive` (`true`/`false`),
  `#WorldPlaces.FilterField`, `#WorldPlaces.FilterText`, `#WorldPlaces.FilterStatus`
  and `#WorldPlaces.Status` read like `Filter: Ort = Paris - 3 von 14 Webcams`
  / `Filter: Place = Paris - 3 of 14 webcams`. `#WorldPlaces.ListCount` stays
  the number of entries of the list; `#WorldPlaces.ItemCount` and
  `#WorldPlaces.Count` count the hits. Without hits the report text says
  `Keine Webcam passt zum Filter.` / `No webcam matches the filter.`

## Rating

- New button **"Bewertung" / "Rating"** (control id `11`, label
  `#WorldPlaces.TranslationRating`) and **F9** (keymap `ACTION_CONTEXT_MENU`,
  also `ACTION_SHOW_ACTIONMENU`) open the rating dialog for the selected
  webcam: `5 / 5` … `0 / 5` plus **"Ohne Bewertung" / "No rating"**, which
  removes the stored rating again.
- The rating (0-5) is stored per image URL in `MediaPortal.xml` (`ratings`,
  same key as the view counters `viewCounts`) and survives reloads from a
  catalog or JSON endpoint. It overrides the `Rating` value of the entry, so it
  works for the read-only catalogs as well; an own list keeps its own `Rating`
  field as fallback.
- `#WorldPlaces.LocationItemRating`, the facade's third line (`x / 5`) and the
  report text use the stored rating.

## Labels and skin templates

- New translated properties (33 MediaPortal languages, same table mechanism as
  `TranslationZoomMap`): `TranslationSearch`, `TranslationSearchParameters`,
  `TranslationSearchTitle`, `TranslationSearchPlace`, `TranslationSearchCountry`,
  `TranslationNoFilter`; `TranslationRating` now uses the same table.
- All 26 per-skin templates in `Skins\` get buttons 10 and 11 with the
  navigation chain 2 → 3 → 4 → 9 → 5 → 10 → 11 → 2. The finished
  DefaultWideHD layout in `extras\DefaultWideHD\WorldPlaces.xml` gets the two
  buttons in its action menu as well (chain 2 → 3 → 4 → 9 → 5 → 10 → 11 → 2).

## Verified

- Reflection test against `dist\WorldPlaces.dll` (ALL PASS): rating fallback
  from the entry (3), stored override (5), stored under `u:<image url>`,
  clear returns to the entry value, rating above 5 clamps to 5; filter: no
  filter keeps all, place `paris` → 2 of 3, title `CAM` → 2 (case-insensitive),
  country `gER` → 1, rating at least 4 → 2, unmatched term → 0; translation
  tables de `Suche nach`, en `Search by`, fr `Rechercher par`, ru
  `Параметры поиска`, unknown culture falls back to `No filter`, further labels
  `Titel` / `No rating`.
- Portable MediaPortal 1.39 client (Backdrop, window 7981 opened directly):
  `WorldPlaces.dll file version: 2.1.26.0`, `WorldPlaces: loaded 4 webcam(s),
  0 error(s)`, `facade items=4 layout=SmallIcons`, `focus moved to facade 50`,
  `media download finished, 0 error(s)`, 0 exception lines; the updated
  Backdrop layout with buttons 10/11 loaded without skin errors.
- MPE1 `WorldPlaces-2.1.26.mpe1` (59,167 bytes, 2 payload entries),
  `verify_mpe1.py` OK.

## Not verified automatically

- The dialogs themselves (search dialog, virtual keyboard, rating dialog) need
  a click/remote run in MediaPortal; the filter and rating logic behind them is
  covered by the reflection test.

## Assets

- `WorldPlaces-2.1.26.mpe1` — installer package (59,167 bytes, SHA-256
  `a1d6b09edb26d4c3a99744813488a13e436c59c8e19348b2fdaefc9446e3c759`)
- `WorldPlaces-2.1.26.mpe1.sha256`
- `WorldPlaces-2.1.26-AnyCPU.zip` — plugin, data, skin templates, docs
  (195,498 bytes, SHA-256
  `52192ccc38c0a65d0e111b41a6b5c384e6a27a41ec9ac08ab25649391636e865`)
- `WorldPlaces-2.1.26-AnyCPU.zip.sha256`
