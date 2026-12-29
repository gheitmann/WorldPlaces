# WorldPlaces 2.1.38

Rating dialog as its own MediaPortal dialog window (window ID 79811) on the
stock `dialogRating.xml` of the active skin.

## Changes

- New `Source/WorldPlacesRatingDialog.cs`: a `GUIDialogSetRating` subclass on the
  MediaPortal dialog layer. MediaPortal draws the dialog layer after the active
  window, so the facade labels and thumbnails of `WorldPlaces.xml` stay below the
  dialog. The in-window background attempts of 2.1.33 to 2.1.37 could not cover
  them: labels of a facade control are drawn by the facade itself.
- The dialog loads the stock `dialogRating.xml` of the active skin, so no skin
  needs a plugin rating layout. It uses the stock heading (2), title (4),
  plus/minus buttons (10/11), OK (12) and star images (100-104). The heading
  (2) shows the rating label, the title label (4) the webcam title. The
  playlist buttons 13 (next item), 14 (Play) and 15 (previous item) are hidden
  and Up/Down/Left/Right of minus, plus and OK are wired directly (the stock
  links run through the hidden buttons on Titan).
- The plugin reloads the skin controls before each open (`PageDestroy` disposes
  them) and inserts an opaque black full-screen image as first child of the
  dialog window; the translucent dim image of a skin (Titan) would otherwise
  let labels of the WorldPlaces window show through behind the dialog.
- Fallback: without `dialogRating.xml`, without the controls above or when a
  star texture referenced by `dialogRating.xml` is missing from the skin
  (DefaultWideHD of MediaPortal 1.39 names `star_middle.png` and
  `starbad_middle.png` without carrying them), the plugin opens the selection
  dialog instead (`0 / 5` to `5 / 5`, `No rating`).
- `WorldPlacesWindow.ShowRatingDialog` opens the dialog with `DoModal` from
  button 11 and F9. `WorldPlacesRatingDialog` overrides `SupportsDelayedLoad`
  to `false`; the `GUIDialogWindow` default of `true` left the skin unloaded
  (`Load()` only stored the file name) and MediaPortal drew "Missing or invalid
  file" over the window. OK applies the selected rating, Back cancels and keeps
  the stored value; rating 0 clears the personal rating so the catalog value
  applies again. Without `dialogRating.xml` the plugin falls back to the
  built-in menu dialog.
- The rating-dialog controls stay removed from all 27 shipped `WorldPlaces.xml`
  layouts and `extras\DefaultWideHD`; the intermediate `WorldPlacesRating.xml`
  files of the 2.1.38 development build are gone.
- `SKINNING.md` describes the dialog window and its stock controls.

## Verification

- Built with `build.ps1` and packaged with `tools/build_mpe1.py`:
  `WorldPlaces.dll` 2.1.38.0, 128,512 bytes, SHA-256
  `289f8d5fbf5fe7abc4051e9d32510601fb69a76fb2c407e978aca9d4b0a10d4a`.
- `tools/verify_mpe1.py` reports OK for `WorldPlaces-2.1.38.mpe1`; payload DLL
  hash equals the built DLL.
- All shipped skin XML files parse; no `WorldPlacesRating.xml` remains in the
  repository or the packages.
- Client test on Titan (isolated client `audit-full-x64`, test list with two
  webcams): dialog opens from F9 with the stock `dialogRating.xml` of the skin,
  plus increments (4 to 5), Down/Up move the focus to OK and back, OK stores
  `rating 5` and the detail block shows `Rating: 5`, reopening shows 5, Back
  cancels without change, Left moves to minus, pressing minus down to 0 and OK
  clears the personal rating (catalog value 4 applies again). Screenshots
  `mp-tools/layout-audit/ratingtest/02_dialog_open.png` to `11_dialog_zero_reopen.png`.
- Client test on DefaultWideHD: star textures of the skin are missing, the
  plugin opens the selection dialog (`0 / 5` to `5 / 5`, `No rating`); selecting
  `4 / 5` stores `rating 4`, the detail block shows `Rating: 4`, Back cancels.
- Backdrop: corners of the dialog screenshots are black (pixel samples 0-6 on
  Titan); no label or thumbnail of the WorldPlaces window shows through around
  the dialog.
- In both clients no `Could not find window 79811`, no initialize error and no
  `Missing or invalid file` entry appears in the MediaPortal log.

## Assets

- `WorldPlaces-2.1.38.mpe1` (`c13fa7d8239528050f46c17aad6f7410c4d103a9ef2cd4df68210a3df5bedfcd`)
  and `.sha256` (recommended)
- `WorldPlaces-2.1.38-AnyCPU.zip` (`3b820b93f2e4c9fbe815dc6ed62a5fea31b85845840f77be2a9ec76a56236b60`)
  and `.sha256`
