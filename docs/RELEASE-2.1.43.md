# WorldPlaces 2.1.43

Restores the rating as a configurable feature next to the favorites button.

## Changes

- Rating is back since 2.1.42 had removed it on request: rating dialog window
  79811 (`WorldPlacesRatingDialog`), `ratings` map in MediaPortal.xml, per-entry
  `Rating` field, rating field and `Reset all ratings` in the settings dialog.
  Search and the filter logic stay removed.
- New switch `EnableRating` in the configuration (checkbox `Enable rating
  (stars and rating dialog)`, default on). When off, button 11 is hidden, the
  dialog does not open (neither via button nor F9 / action menu) and the rating
  part is dropped from the detail line. Stored ratings stay untouched.
- Rating values are per image URL (`RatingOverrides`, same key as the view
  counters); the `Rating` value of a list or JSON entry is the fallback. 0 in
  the dialog removes the user rating so the entry value applies again. The
  rating field in the settings dialog edits the same user rating.
- New properties: `#WorldPlaces.LocationItemRating` (effective value, empty for
  0), `#WorldPlaces.LocationItemStats` (single line `Bewertung: 4, Aufrufe: 12`
  / `Rating: 4, Views: 12`, without the rating part when the feature is off),
  `#WorldPlaces.RatingEnabled` (`true`/`false`), `#WorldPlaces.CatalogOnRight`
  (`11` while the rating button is visible, `2` otherwise) and
  `#WorldPlaces.TranslationRating`.
- Button 11 (`#WorldPlaces.TranslationRating`) is back in all 27 shipped skin
  layouts: second button row at posX 540, 220 x 44 (scaled per resolution),
  `<visible>!string.equals(#WorldPlaces.RatingEnabled,false)</visible>`,
  `<onleft>13</onleft>`, `<onright>2</onright>`. Catalog button 13 uses
  `<onright>#WorldPlaces.CatalogOnRight</onright>` so navigation does not land
  on the hidden button when the rating is off. The detail label uses
  `#WorldPlaces.LocationItemStats`.
- `F9` (context/action menu) opens the rating dialog again.
- `WorldPlacesSettings` loads, saves and normalizes `enableRating` and
  `ratings`; the view counter code is unchanged. `build.ps1` compiles
  `Source\WorldPlacesRatingDialog.cs`.

## Verification

- Built with `csc.exe` (same sources and references as `build.ps1`):
  `WorldPlaces.dll` 2.1.43.0, 127,488 bytes, SHA-256
  `19bc696d406ba349627b95890dc357630c28c0407dcf8e492abfeb93b9316dd5`.
- Reflection probe against the built DLL: 13 checks, all pass (default on,
  entry rating fallback, override precedence, disabled returns 0 and keeps the
  override, clear falls back to the entry value, `ResetAllRatings` clears
  overrides and own list ratings but keeps catalog entry values, `Normalize`
  drops values above 5).
- Skin layout linter over all 27 `Skins\<name>` folders: 0 findings.
- Fixture regression suite `mp-tools\tests\test_skin_tools.py`: 61 checks,
  0 failures.
- `tools/verify_mpe1.py`: OK (2 files, AnyCPU, 2 payload entries).

## Assets

- `WorldPlaces-2.1.43.mpe1`
  (`0e8273b15a0d8a64db379b0b9b2f58d14af2d3d15b275cca67c7daf15ed84240`)
  and `.sha256` (recommended; plugin DLL and catalog data only)
- `WorldPlaces-2.1.43-AnyCPU.zip`
  (`30eea7cf13c3aa489b22037b32f7cdf6f4db5c374dcce4c55b8d5d2a42992669`)
  and `.sha256` (all 27 skin layouts, Data and the plugin DLL)
