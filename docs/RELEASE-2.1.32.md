# WorldPlaces 2.1.32

The active list can now be switched from inside the WorldPlaces window: a new
button `Katalog...` / `Catalog...` (control 13) opens a selection dialog with
all built-in catalogs, the configured own lists and — when a Windy API key is
stored — `Windy Webcams (windy.com)`. The configuration dialog is no longer
needed for a quick switch.

## Changes

- New window button control 13 (`#WorldPlaces.TranslationCatalog`): opens the
  `GUIDialogSelect` list dialog, marks the active entry with `(aktiv)` /
  `(active)` and ignores the unchanged selection.
- Choosing another entry writes `listSource`, `catalog` and `ownListId` through
  `WorldPlacesSettings.Save()` (the same fields the configuration dialog
  stores), clears an active search filter, adjusts the refresh interval (Windy
  stays limited to nine minutes) and reloads the list with `LoadWebcams(false)`.
  A still running load is discarded via `loadGeneration`.
- New translated label key `catalog` (German `Katalog...`, English
  `Catalog...`, 31 MediaPortal languages).
- Skin templates: all 27 `Skins/<skin>/WorldPlaces.xml` and
  `extras/DefaultWideHD/WorldPlaces.xml` place button 13 below the button row
  (x 80, y 905, 400x44) and include it in the focus chain
  (`11 -> 13 -> 2`, `2` left -> `13`). `SKINNING.md` and `README.md` document
  the control and the dialog.

## Verified

- `csc.exe` build from `dist/build-local.rsp`: `WorldPlaces.dll` file version
  `2.1.32.0`, 124,416 bytes, SHA-256
  `e2c53e95d2cfd962f933031a12623c63eec3cb7409b8b8599a1eba2a62f030a4`.
- Reflection probe against the built DLL: `AssemblyVersion` 2.1.32.0,
  `CatalogButtonId` = 13, methods `ShowListDialog` and `IsActiveChoice`
  present, `TranslateSearch("catalog", de/en/fr/ru/zh/xx)` returns
  `Katalog...` / `Catalog...` / `Catalogue...` and falls back to `Catalog...`
  for an unknown language.
- All 27 skin XMLs in the ZIP parse as XML and contain control 13 with the
  `#WorldPlaces.TranslationCatalog` label; `extras/DefaultWideHD/WorldPlaces.xml`
  parses as well.
- MPE1 `WorldPlaces-2.1.32.mpe1` (66,487 bytes, 2 payload entries),
  `verify_mpe1.py` OK, manifest version 2.1.32.0, payload DLL SHA-256 equals
  the built DLL; ZIP `WorldPlaces-2.1.32-AnyCPU.zip` (329,984 bytes, 168
  entries) contains the same DLL.

## Not verified automatically

- Visual and remote-control pass in MediaPortal: focus path `Rating -> Catalog
  -> Location`, the dialog list and the reload after switching between the
  catalog, an own list and Windy.

## Assets

- `WorldPlaces-2.1.32.mpe1` — installer package (66,487 bytes, SHA-256
  `5b4a639d9963693f47d7d9e439e8c46b9d0078e8d113b08d44f70760f85ae3a3`)
- `WorldPlaces-2.1.32.mpe1.sha256`
- `WorldPlaces-2.1.32-AnyCPU.zip` — plugin, data, skin templates, docs and
  sources (329,984 bytes, SHA-256
  `3092cef76e629ec12eb0dc3cae62f0ed1f4349bd5cfddaec9b19796c431acf05`)
- `WorldPlaces-2.1.32-AnyCPU.zip.sha256`
