# WorldPlaces 2.1.35

DefaultWideHD rating dialog background and missing heading fix.

## Changes

- The rating dialog background in both DefaultWideHD layouts now uses the
  stock catalog background `context_background.png` at x 419, y 140,
  1048x710 -- the same control rectangle as `DialogSelect.xml` (window 2000,
  `Katalog / Liste wählen`). A `black.png` base of the same size sits below it
  and closes the texture's transparent rounded corners, so no main-window
  list or image can show through inside the dialog rectangle.
- The background controls remain before the heading, stars and rating list in
  `<controls>`. If the background is placed after the heading, it covers
  `#WorldPlaces.RatingHeading` (`Bewertung: Rotes Rathaus` / `Rating: ...`);
  this was the cause of the missing title in the screenshot.
- Catalog background geometry for skin authors: the select dialog image
  control is x 419, y 140, width 1048, height 710 with
  `context_background.png`. The texture is 546x366 with a 12/11 px transparent
  margin, so its visible blue frame is about x 442, y 161, 998x662.
- The previous texture `dialog_background.png` has a much larger transparent
  margin (opaque frame only about x 479..1409, y 206..755 at the same control
  rectangle), which made the panel look too small and non-covering.
- `SKINNING.md` and `CHANGELOG.md` updated; `extras/DefaultWideHD/WorldPlaces.xml`
  carries the same controls.

## Verified

- `csc.exe` build from `dist/build-local.rsp`: `WorldPlaces.dll` file version
  `2.1.35.0`, 126,464 bytes, SHA-256
  `c898e2a2e591a23d4fb7353fa8bacb2a9ebb14aa24972dba80946c930d659385`.
- XML parse and control order: both DefaultWideHD layouts parse; order is
  dim (70) -> black base (0) -> `context_background.png` (0) -> heading (71)
  -> stars (61-65) -> rating list (60). All rating controls lie inside the
  opaque area of the background control.
- MPE1 `WorldPlaces-2.1.35.mpe1` (67,031 bytes, 2 payload entries),
  `verify_mpe1.py` OK, manifest version 2.1.35.0, payload DLL SHA-256 equals
  the built DLL.
- ZIP `WorldPlaces-2.1.35-AnyCPU.zip` (331,705 bytes, 168 entries) contains
  the same DLL and the updated DefaultWideHD layout (byte-identical to the
  repository file).

## Not verified automatically

- Visual and remote-control pass in MediaPortal for the corrected rating
  dialog background and heading. The fix is based on the stock
  `DialogSelect.xml` geometry and a pixel analysis of the screenshot from the
  report.

## Assets

- `WorldPlaces-2.1.35.mpe1` -- installer package (67,031 bytes, SHA-256
  `9781600a6411f66fcbc1c05cf6ba089af19ef8e611b8c779677e03ff196e4982`)
- `WorldPlaces-2.1.35.mpe1.sha256`
- `WorldPlaces-2.1.35-AnyCPU.zip` -- plugin, data, skin templates, docs and
  sources (331,705 bytes, SHA-256
  `2b90585bf1d1bfe40efe5fe93ec3e4f66bb8ba35e6e18e310109e505c18f019f`)
- `WorldPlaces-2.1.35-AnyCPU.zip.sha256`
