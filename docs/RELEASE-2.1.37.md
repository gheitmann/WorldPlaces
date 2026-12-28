# WorldPlaces 2.1.37

Rollback of the facade and rating-dialog changes introduced in 2.1.34 to 2.1.36.
This release restores the 2.1.33 behaviour.

## Changes

- `WorldPlacesWindow`: removed the `IconImage` assignment on facade items and the
  `HideControl`/`ShowControl` calls that hid the facade while the rating dialog was
  open. Both changed how third-party skins rendered the list and the facade.
- All shipped skin layouts under `Skins\` and `extras\DefaultWideHD\WorldPlaces.xml`
  are back at the 2.1.33 versions (no rating-dialog background controls and no
  `RatingDialogActive` visibility conditions).
- Kept from 2.1.34/2.1.36: the settings dialog layout (full-width `Count views ...`
  checkbox, `Reset all views` / `Reset all ratings` on their own row, taller form)
  and the list row label without the appended rating suffix.

## Verification

- Built with `csc.exe` (Framework64 v4.0.30319) from the repository sources:
  `WorldPlaces.dll` 2.1.37.0, 126,464 bytes, SHA-256
  `372aad3a87032bc31d659aae15d60d0e05ae2486ff2675610cefc314b2f7f8da`.
- Portable MediaPortal 1.39 with DefaultWideHD and the 2.1.33
  `extras\DefaultWideHD\WorldPlaces.xml` layout: 39 webcams loaded, list view shows
  text rows without row thumbnails, detail preview visible, F9 rating dialog opens
  and closes; no missing texture or exception lines for WorldPlaces.
- MPE1 and ZIP contain the identical DLL hash.

## Assets

- `WorldPlaces-2.1.37.mpe1` and `.sha256` (recommended)
- `WorldPlaces-2.1.37-AnyCPU.zip` and `.sha256`
