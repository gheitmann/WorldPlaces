# WorldPlaces 2.1.46 (private local build)

This is a private local build for testing; it is not published as a GitHub release.

Base: 2.1.45 plus the search/filter feature that 2.1.42 removed.

## Search and filter

- Button 10 opens the search dialog: `Title`, `Place`, `Country`, `Rating`, `No filter`.
- `Title`/`Place`/`Country` open MediaPortal's virtual keyboard. An empty text clears the filter.
- `Rating` filters by "at least N" stars (5..1).
- While a filter is active the status line shows `Filter: <field> = <value> - N of M webcams`.
- If no webcam matches, the window shows the "No webcam matches the filter." report text and
  focuses button 12 (`#WorldPlaces.TranslationRestoreList`) to restore the full list.
- The filter resets when the window is opened from the main menu or when the list/catalog changes.
  It survives returning from the map overlay and a timer refresh.

## Button IDs and properties

- 10: Search (`#WorldPlaces.TranslationSearch`)
- 11: Rating (`#WorldPlaces.TranslationRating`)
- 12: Restore full list (`#WorldPlaces.TranslationRestoreList`, visible when `#WorldPlaces.ListEmpty` is `true`)
- 13: Catalog / list selection
- 14: Favorites (`#WorldPlaces.TranslationFavorite`, new position; 2.1.45 had favorites on 10)
- Skin properties: `#WorldPlaces.FilterActive`, `#WorldPlaces.FilterField`, `#WorldPlaces.FilterText`,
  `#WorldPlaces.FilterStatus`, `#WorldPlaces.ListEmpty`, `#WorldPlaces.ListCount`,
  `#WorldPlaces.ItemCount`, `#WorldPlaces.Count`, and `#WorldPlaces.ReportText`.
- Translation properties: `#WorldPlaces.TranslationSearch`, `#WorldPlaces.TranslationSearchParameters`,
  `#WorldPlaces.TranslationSearchTitle`, `#WorldPlaces.TranslationSearchPlace`,
  `#WorldPlaces.TranslationSearchCountry`, `#WorldPlaces.TranslationNoFilter`,
  `#WorldPlaces.TranslationRestoreList` (all languages from 2.1.41).

Skins that already used the 2.1.41 layout (10 search, 11 rating, 12 restore, 13 catalog) work
unchanged. Skins from 2.1.42..2.1.45 label button 10 as favorites; those must be updated to show
search on 10 and favorites on 14. `Skins/Generic/WorldPlaces.xml` in this archive is updated.

## Install

1. Close MediaPortal.
2. Copy `Plugins/Windows/WorldPlaces.dll` to `Plugins\Windows\WorldPlaces.dll`.
3. Copy `Data/*.json` to `Plugins\Windows\Data\` if the webcam catalog data changed (no data change in this build).
4. Copy/merge the private skin file into your skin directory.
5. Start MediaPortal and open World Places.

No GitHub release, no tag, no public package is created for this build.
