# WorldPlaces 2.1.28

Follow-up to the rating dialog in 2.1.27 from the conversation: the stars now
follow the highlighted list entry, and all stored ratings can be reset from
the plugin configuration.

## Rating dialog

- The number of visible stars follows the entry highlighted in the rating
  list: `0 / 5` shows no star, `4 / 5` four stars, `Ohne Bewertung` /
  `No rating` none. The stars update on every selection change.
- New properties `#WorldPlaces.RatingStar1Visible` … `RatingStar5Visible`
  (`true`/`false`) and `#WorldPlaces.RatingStarCount` (`0` … `5`). The texture
  properties `#WorldPlaces.RatingStar1` … `RatingStar5` still carry
  `WorldPlaces_star_on.png` / `WorldPlaces_star_off.png` and change with the
  selection as well.
- A skin with a static star texture can hide the unused stars per control, for
  example with the DefaultWideHD `star.png`:

  ```xml
  <texture>star.png</texture>
  <visible>string.equals(#WorldPlaces.RatingDialogActive,true)+string.equals(#WorldPlaces.RatingStar1Visible,true)</visible>
  ```

  The DefaultWideHD layouts (`Skins\DefaultWideHD` and
  `extras\DefaultWideHD`) use this form.

## Configuration

- New button "Reset all ratings" in the plugin configuration clears the stored
  ratings (`ratings` in MediaPortal.xml) and sets the rating of the own-list
  entries to 0 (confirmation prompt, saved with OK).

## Verified

- `WorldPlaces.dll` builds with `csc` from the installed 1.39 assemblies, file
  version 2.1.28.0.
- Reflection probe against `dist\WorldPlaces.dll` (ALL PASS):
  `ResetAllRatings` clears the override dictionary and own-list ratings;
  `SetRatingStars` sets texture, `RatingStarNVisible` and `RatingStarCount`
  correctly for 0 … 5 stars.
- WinForms probe opens the setup form (STA): both "Reset all views" and
  "Reset all ratings" buttons exist.
- All 27 skin files, 27 overlay files and `extras\DefaultWideHD\WorldPlaces.xml`
  parse as XML; the DefaultWideHD layouts carry the `star.png` controls with
  the `RatingStarNVisible` conditions.
- MPE1 `WorldPlaces-2.1.28.mpe1` (61,168 bytes, 2 payload entries),
  `verify_mpe1.py` OK; DLL in the package matches the built DLL (SHA-256
  `3eeb6a8d1cfbd6f4b517059e2dd54c78cdebd0e83ef144e43fd5ab1cc73139fa`).

## Not verified automatically

- A MediaPortal client run was not started in this run. The live highlight
  update (list selection changes the stars) and the reset button click need a
  click/remote pass in MediaPortal.

## Assets

- `WorldPlaces-2.1.28.mpe1` — installer package (61,168 bytes, SHA-256
  `2c383067438979d08fd28a12c1f0b77079e1f7c7b1f8297bb1a2b5f87f9aa952`)
- `WorldPlaces-2.1.28.mpe1.sha256`
- `WorldPlaces-2.1.28-AnyCPU.zip` — plugin, data, skin templates, docs and
  sources (318,375 bytes, SHA-256
  `930f080272e2d6e7aedbf5a30561fff511ea1b197c45ac48e09aa0e2d1ebcfba`)
- `WorldPlaces-2.1.28-AnyCPU.zip.sha256`
