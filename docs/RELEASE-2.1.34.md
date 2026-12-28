# WorldPlaces 2.1.34

DefaultWideHD rating dialog background and settings dialog layout fix.

## Changes

- DefaultWideHD rating dialog: the layout now contains an opaque background
  panel (`dialog_background.png`, control id 0, x 419, y 140, 1048x710 — the
  size of the `Katalog / Liste wählen` select dialog) between the dim layer
  and the heading. The stars, heading and rating list no longer float directly
  over the dimmed webcam list. Both DefaultWideHD layouts
  (`Skins\DefaultWideHD\WorldPlaces.xml` and
  `extras\DefaultWideHD\WorldPlaces.xml`) carry the control.
- Settings dialog: the `Count views when an image is shown in the overlay`
  checkbox is now full width on one line instead of wrapping to a clipped
  second line; `Reset all views` and `Reset all ratings` moved to the row
  below, and the form grew by 34 pixels so the Windy fields stay visible.
- `SKINNING.md` documents the optional background control; `CHANGELOG.md` has
  the 2.1.34 entry.

## Verified

- `csc.exe` build from `dist/build-local.rsp`: `WorldPlaces.dll` file version
  `2.1.34.0`, 126,464 bytes, SHA-256
  `40c34e9887116f86fc6af3dec8e1bd3bb9eb5c95086725a59af8606655e4fa39`.
- Reflection probe against the built DLL (STA thread): `AssemblyVersion`
  2.1.34.0; `WorldPlacesSetupForm` client size 820x760; `countViewsBox` bounds
  14,120 516x24; `resetViewsButton` 14,148 120x26; `resetRatingsButton`
  140,148 135x26; `windyLimitBox` 104,305.
- XML parse: `Skins/DefaultWideHD/WorldPlaces.xml` (33 controls) and
  `extras/DefaultWideHD/WorldPlaces.xml` (45 controls) parse; the rating
  dialog background control is present in the ZIP layout.
- MPE1 `WorldPlaces-2.1.34.mpe1` (67,029 bytes, 2 payload entries),
  `verify_mpe1.py` OK, manifest version 2.1.34.0, payload DLL SHA-256 equals
  the built DLL; ZIP `WorldPlaces-2.1.34-AnyCPU.zip` (331,642 bytes, 168
  entries) contains the same DLL and the updated DWHD layout.

## Not verified automatically

- Visual and remote-control pass in MediaPortal for the rating dialog
  background and the widened settings checkbox.

## Assets

- `WorldPlaces-2.1.34.mpe1` — installer package (67,029 bytes, SHA-256
  `6747f19d832774e2ed97e6416c86ba57194b5aafac5dda44b2b729a67a0abe69`)
- `WorldPlaces-2.1.34.mpe1.sha256`
- `WorldPlaces-2.1.34-AnyCPU.zip` — plugin, data, skin templates, docs and
  sources (331,642 bytes, SHA-256
  `e11631e605aa6c3dec5a1f75752765185da49b797a1e2eb944dc58668a8287d3`)
- `WorldPlaces-2.1.34-AnyCPU.zip.sha256`
