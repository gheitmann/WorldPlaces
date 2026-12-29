# WorldPlaces 2.1.45

Fixes empty entries in the facade after switching the view: inactive facade layouts no longer keep stale items across reloads.

## Cause

MediaPortal's `GUIFacadeControl.Clear()` (`Core/guilib/GUIFacadeViewControl.cs`) clears only the layout that matches `CurrentLayout` and disposes the shared `_itemList`. The other layout controls (`GUIListControl`, `GUIThumbnailPanel`, `GUIFilmstripControl`, `GUICoverFlow`) keep their own item lists, while `GUIFacadeControl.Add()` appends every new item to all layouts. So after each reload (refresh timer, refresh button, catalog switch) the inactive layouts held the previous generation plus the new one. The old items pointed to cache images that had already been deleted when the new images arrived, so switching to such a view showed empty entries until the next refresh cleared the now active layout.

## Changes

- `WorldPlacesWindow.ClearItems()` now calls `Clear()` on `ListLayout`, `AlbumListLayout`, `PlayListLayout`, `ThumbnailLayout`, `FilmstripLayout` and `CoverFlowLayout` before `Facade.Clear()`. Failures are caught and logged as `WorldPlaces: could not clear facade layouts: <type>`. No skin change; no MediaPortal patch.
- The `WorldPlaces: facade items=... layout=...` log line now ends with `layouts=list=..,thumbnail=..,filmstrip=..,coverflow=..` so the client log shows whether all layouts carry the same item count after a reload.

## Verification

- Built with `csc.exe` (same sources and references as `build.ps1`): `WorldPlaces.dll` 2.1.45.0, 128,512 bytes, SHA-256 `6688c02a9c5a91057d7c64d2d268c36a3e56605a030712ec411944faa09fd61a`.
- Reflection probe against the built DLL: version 2.1.45.0, `ClearLayouts(null)` and `LayoutCounts(null)` present and null-safe.
- `test_skin_tools.py`: 61 checks, 0 failures. `verify_mpe1.py`: OK (2 files, 2 payload entries, AnyCPU, manifest version 2.1.45, installer sections and `InstallFiles` present). MPE1 payload DLL SHA-256 equals the build (`6688c02a...fd61a`). Asset hashes: MPE1 `a9a75237516f346e3aa7d1dba5e8f7c0afc017a62fa72060bbf420a76d3d8b0d`, ZIP `b9ddeffc0356b563ec23f174e3e558d44981001572b0a727efca387169fa90c8`.
- Client check (reload, switch to filmstrip / cover flow, screenshots and `layouts=` counts equal) queued as GUI test `gui-0005`.

## Assets

- `WorldPlaces-2.1.45.mpe1` and `.sha256` (recommended; plugin DLL and catalog data only)
- `WorldPlaces-2.1.45-AnyCPU.zip` and `.sha256` (all 27 skin layouts, Data and the plugin DLL)
