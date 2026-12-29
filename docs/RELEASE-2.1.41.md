# WorldPlaces 2.1.41

Localization fix for the main button row and for the remaining plugin texts
that followed the Windows UI language instead of the selected MediaPortal
language.

## Changes

- New translated properties for the 34 MediaPortal languages:
  `#WorldPlaces.TranslationLocationMenu` (`Ort...` / `Place...`),
  `#WorldPlaces.TranslationView` (`Ansicht...` / `View...`) and
  `#WorldPlaces.TranslationRefresh` (`Aktualisieren` / `Refresh`).
- All 27 `Skins\<name>\WorldPlaces.xml` files: controls 2, 4 and 9 now use
  these properties instead of fixed German text. No geometry changed; the
  layout is the same as in 2.1.40.
- The plugin language flag is now derived from the selected MediaPortal
  language (`CurrentLanguageCode()`), not from `CultureInfo.CurrentUICulture`.
  With English MediaPortal on German Windows this fixes `Datum/Zeit` ->
  `Date/Time`, `Aufrufe` -> `Views`, rating/report/dialog headings, catalog
  and list display names. German MediaPortal output is unchanged.
- `SKINNING.md` documents the new properties.

## Verification

- Visual matrix with the isolated portable client on Titan, English and
  German, 1920x1080 and 1280x720 (`mp-tools\layout-audit\vistest.py`):
  4 runs, 12 screenshots, `errors: none`.
  English: `Place...`, `Map off`, `View...`, `Refresh`, `Map zoom`,
  `Search by`, `Rating`; info lines `Location: ...`, `Date/Time: ...`,
  `Rating: 4, Views: 1532`; overlay `BACK: close`; rating dialog `Rating`.
  No German text in the English run. German run unchanged:
  `Ort...`, `Karte aus`, `Ansicht...`, `Aktualisieren`, `Kartenzoom`,
  `Suche nach`, `Bewertung`, `Datum/Zeit`, `Aufrufe`.
  All seven button labels are complete and un-clipped at both resolutions.
- Both new translation tables have 34 non-empty entries, one per language
  code used by the existing translation tables.
- Fixture regression suite `mp-tools\tests\test_skin_tools.py`:
  61 checks, 0 failures.
- Skin layout linter over all 27 `Skins\<name>` folders: 54 windows, 675
  controls, 0 findings; the only entries are the expected host includes
  `aMPed.settings.xml` in aMPed `WorldPlaces.xml` and
  `WorldPlacesOverlay.xml`.
- Built with `build.ps1`, packaged with `tools/build_mpe1.py`;
  `tools/verify_mpe1.py` reports OK. `WorldPlaces.dll` 2.1.41.0, 131,072
  bytes, SHA-256
  `e23a67b291850472888a02ba34e63665e0592b1ad4ab297899a08e3043c53634`.

## Assets

- `WorldPlaces-2.1.41.mpe1` (`b8ff075a2f85cb3f4851b879de1666f7dc8dbea4e602a6fe88ff6b7230da48c7`)
  and `.sha256` (recommended)
- `WorldPlaces-2.1.41-AnyCPU.zip` (`4a540a23858f13974398d6157da88e3beea631f38347900e73890dbd6fd19327`)
  and `.sha256`
