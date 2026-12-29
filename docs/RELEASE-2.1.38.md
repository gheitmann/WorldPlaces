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
  plus/minus buttons (10/11), OK (12) and star images (100-104). The playlist
  buttons 13 (next item), 14 (Play) and 15 (previous item) are hidden.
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

- Built with `csc.exe` (Framework64 v4.0.30319) from the repository sources:
  `WorldPlaces.dll` 2.1.38.0, 126,464 bytes, SHA-256
  `3ef03bc0e63312958130a1976ccba9a1487aef9a4316360e5d16e88c7987aea7`.
- Reflection probe against the built DLL: `WorldPlaces.WorldPlacesRatingDialog`
  public, base `MediaPortal.Dialogs.GUIDialogSetRating`, `GetID` 79811,
  `SupportsDelayedLoad` false, parameterless constructor present.
- Client test gui-0001 (first 2.1.38 build, plugin-owned layout) showed the
  delayed-load gap: window 79811 was routed but its skin file was never loaded.
- All shipped skin XML files parse; no `WorldPlacesRating.xml` remains in the
  repository or the packages.
- All 12 installed skins carry a `dialogRating.xml` with window ID 2013 and the
  controls 2, 4, 10, 11, 12 and 100-104.
- MPE1 payload DLL hash equals the built DLL; `tools/verify_mpe1.py` reports OK.
- Client verification pending (`MP1 GUI-Test` queue).

## Assets

- `WorldPlaces-2.1.38.mpe1` (`3f858b1708beebe62aa34134e01716a91d247c616da27e28d63f9847082e9e33`)
  and `.sha256` (recommended)
- `WorldPlaces-2.1.38-AnyCPU.zip` (`834a0e39540e3d13981aed39a8e534cfe8364b79889513a160edfb9b7d81e76f`)
  and `.sha256`
