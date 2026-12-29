# WorldPlaces 2.1.42

Removed search and rating; added a favorites button backed by a catalog list.

## Changes

- Search and rating removed completely: the search dialog and filter logic,
  the rating dialog (`WorldPlacesRatingDialog`), `ratings` persistence, rating
  overrides, rating fields in the configuration dialog and all rating/filter
  controls and properties. Old `ratings` entries in MediaPortal.xml are left
  untouched but no longer read or written.
- New favorites button (control 10, label `#WorldPlaces.TranslationFavorite`):
  adds the focused webcam (list, thumbnail, filmstrip or coverflow) to the
  favorites list, or removes it again. The label switches between
  `Zu Favoriten hinzufügen` / `Aus Favoriten entfernen`
  (`Add to favorites` / `Remove from favorites`) in all 34 MediaPortal
  languages. Button width is 400 px in all 27 shipped skin layouts so neither
  label is clipped.
- Favorites are stored as a normal catalog list `favorites.json` in the
  catalog folder (`Data\\`; fallback `ProgramData\\Team MediaPortal\\MediaPortal\\WorldPlaces\\`
  when the plugin folder is read-only), not in MediaPortal.xml. The list
  appears as `Favoriten` / `Favorites` in the existing `Katalog...` /
  `Catalog...` dialog (control 13) and in the configuration. The catalog loader
  skips the file for the regular catalog list and resolves the id `favorites`
  through the favorites store.
- New properties: `#WorldPlaces.TranslationFavorite`,
  `#WorldPlaces.TranslationFavorites`, `#WorldPlaces.FavoriteSelected`,
  `#WorldPlaces.FavoriteCount`. Removed properties: all `Filter*`, `ListEmpty`,
  `LocationItemRating`, `TranslationRating` and the search/rating translation
  properties.
- All 27 `Skins\\<name>\\WorldPlaces.xml` and
  `extras\\DefaultWideHD\\WorldPlaces.xml` drop the old search and rating
  buttons (former ids 10 and 11), the restore-list button (id 12) and the
  rating labels. `README.md` and `SKINNING.md` document the favorites list.

## Verification

- MediaPortal client run (`audit-full-x64`, Titan, `favoritest.py`):
  button 10 writes `favorites.json` (`WorldPlaces: favorite added: ...`),
  a second press removes it (`favorite removed`), a third press adds it again;
  the catalog dialog lists `Favorites (1)` first and selecting it logs
  `WorldPlaces: list switched to catalog:favorites` with `facade items=1`.
  Screenshots show the complete label `Remove from favorites` without
  clipping or overlap.
- Reflection test of `WorldPlacesFavoritesStore`: empty load, add, save
  (`favorites.json` written), reload, contains, catalog lookup `favorites`
  and `LoadAll` excludes the favorites file, remove and save all pass.
- Fixture regression suite `mp-tools\\tests\\test_skin_tools.py`:
  61 checks, 0 failures.
- Skin layout linter over all 27 `Skins\\<name>` folders:
  27 windows, 0 findings (one expected missing include `aMPed.settings.xml`).
- Built with `build.ps1`, packaged with `tools/build_mpe1.py`;
  `tools/verify_mpe1.py` reports OK (2 files, AnyCPU, 2 payload entries).
  `WorldPlaces.dll` 2.1.42.0, 115,712 bytes, SHA-256
  `daf3aca138dd0bab2952e012382deb45b180690e85d9c052f9561df86594802a`.

## Assets

- `WorldPlaces-2.1.42.mpe1` (`6d779ac5da4b6ec42bebaa4c0d9d484e90fe90f8f4683290237c8e32e231635e`)
  and `.sha256` (recommended; plugin DLL and catalog data only)
- `WorldPlaces-2.1.42-AnyCPU.zip` (`dd03103b60001e07bc7eebf6c74c13e1dab6b797ad534acd583cb43a24faa5f1`)
  and `.sha256` (includes all 27 updated skin templates and sources)
