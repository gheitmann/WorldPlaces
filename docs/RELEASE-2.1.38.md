# WorldPlaces 2.1.38

Rating dialog as its own MediaPortal dialog window (window ID 79811).

## Changes

- New `Source/WorldPlacesRatingDialog.cs`: a `GUIDialogWindow` on the MediaPortal
  dialog layer. MediaPortal draws the dialog layer after the active window, so the
  facade labels and thumbnails of `WorldPlaces.xml` stay below the dialog. The
  in-window background attempts of 2.1.33 to 2.1.37 could not cover them: labels
  of a facade control are drawn by the facade itself.
- `WorldPlacesWindow.ShowRatingDialog` opens the dialog with `DoModal` from
  button 11 and F9. The dialog lists `0 / 5` to `5 / 5` plus `Ohne Bewertung` /
  `No rating`, puts the current value under the cursor and updates the stars
  while the selection moves. OK applies the row, Back cancels and keeps the
  stored value. `GUIWindowManager.CanLoad` / a missing `WorldPlacesRating.xml`
  falls back to the built-in menu dialog.
- The rating dialog controls moved from `WorldPlaces.xml` into the new
  `WorldPlacesRating.xml` in all 27 shipped skins and in `extras\DefaultWideHD`,
  same IDs (70 dim, 71 heading, 61-65 stars, 60 list) and same properties
  (`#WorldPlaces.RatingHeading`, `#WorldPlaces.RatingStar1` ... `5`,
  `#WorldPlaces.RatingStarNVisible`, `#WorldPlaces.RatingStarCount`,
  `#WorldPlaces.RatingDialogActive`).
- Both DefaultWideHD layouts add the opaque dialog panel (`black.png` control 0
  plus `context_background.png` control 1, x 419, y 140, 1048x710) between the
  dim layer and the heading.
- `tools/migrate_rating_dialog.py` splits the layouts; `SKINNING.md` describes
  the dialog file and window 79811.

## Verification

- Built with `csc.exe` (Framework64 v4.0.30319) from the repository sources:
  `WorldPlaces.dll` 2.1.38.0, 127,488 bytes, SHA-256
  `a70a81c882dbdf865435e0648d264ac014a0991b26b81b1711afa292652d5507`.
- Reflection probe against the built DLL: `WorldPlaces.WorldPlacesRatingDialog`
  public, base `MediaPortal.Dialogs.GUIDialogWindow`, `GetID` 79811, parameterless
  constructor present; `SetRatingStars` on `WorldPlacesWindow` present.
- All 83 skin XML files (plus the two `extras` files) parse; no control
  navigation in `WorldPlaces.xml` still points to the moved control IDs.
- MPE1 payload DLL hash equals the built DLL; `tools/verify_mpe1.py` reports OK,
  manifest carries the Welcome/Install/Complete sections.
- Client verification pending (`MP1 GUI-Test` queue).

## Assets

- `WorldPlaces-2.1.38.mpe1` and `.sha256` (recommended)
- `WorldPlaces-2.1.38-AnyCPU.zip` and `.sha256`
