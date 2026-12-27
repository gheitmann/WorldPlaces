# WorldPlaces 2.1.27

Details from the conversation after 2.1.26: the rating dialog now shows the
value as stars, the list does no longer draw the rating over the place text,
the keyboard caption is gone and an empty filter result offers a button to
restore the full list.

## Rating dialog

- The rating dialog is an in-window overlay instead of the skin's
  `DialogSelect.xml`: heading (`Bewertung: <title>`), a row of five 40 px stars
  under it (centre distance 60 px, about 1.5 star widths; filled stars in gold,
  the rest grey) and a list `0 / 5` … `5 / 5` followed by `Ohne Bewertung` /
  `No rating`.
- The list order is 0 / 5 first, 5 / 5 last; the current value is preselected
  (the stored user rating, or `Ohne Bewertung` when the user has not rated the
  webcam yet).
- New properties: `#WorldPlaces.RatingDialogActive` (`true`/`false`),
  `RatingHeading`, `RatingStar1` … `RatingStar5` (texture names
  `WorldPlaces_star_on.png` / `WorldPlaces_star_off.png`).
- New controls in the skins: 60 (listcontrol), 61-65 (stars), 70 (dim), 71
  (heading), visible only while `RatingDialogActive` is `true`. Layouts without
  control 60 keep working with the plain selection dialog (now also 0 / 5 to
  5 / 5 plus No rating).
- `F9`, `BACK` and `Esc` close the overlay without changing the rating.

## List and search

- The rating is appended to the place label in the list (`Berlin, Germany  -
  3 / 5`); the third label is no longer used. In the 1.39 list control the
  second and third labels are drawn on the same line, so `2 / 5` overlapped the
  place text as soon as a rating was set.
- The search keyboard no longer sets a caption above the input box; the
  `Suche nach …` line stayed over the keyboard input field in DefaultWideHD.
- New button control 12 (`#WorldPlaces.TranslationRestoreList`, `Volle Liste
  wiederherstellen` / `Restore full list`), visible while
  `#WorldPlaces.ListEmpty` is `true` (active filter, no hits). A press clears
  the filter and puts the focus back on the facade; when a filter leaves no
  entry the plugin moves the focus onto the button.
- New translation table key `restoreList` for all 33 MediaPortal languages.

## Skins

- All 27 layout folders in `Skins\` and `extras\DefaultWideHD\WorldPlaces.xml`
  contain the overlay controls and the star textures in `Media\`; `Apollo`,
  `Backdrop` and `Titan` got their `Media\` folder with the two star files.
- `SKINNING.md` documents the controls, properties and textures.

## Verified

- Reflection probe against `dist\WorldPlaces.dll` (ALL PASS): rating storage and
  fallback as before; `BuildItemLabel2` (`Paris, France`, `Hamburg, Germany  -
  4 / 5`, `2 / 5`, stored rating overrides entry); star textures for 0-5 filled
  stars; restore labels de/en/fr/ru plus English fallback.
- `WorldPlaces.dll` builds with `csc` from the installed 1.39 assemblies,
  file version 2.1.27.0.
- All 27 skin files plus `extras\DefaultWideHD\WorldPlaces.xml` parse as XML;
  the new list items are empty in the layout and filled by the plugin.
- MPE1 `WorldPlaces-2.1.27.mpe1` (60,862 bytes, 2 payload entries),
  `verify_mpe1.py` OK; package version 2.1.27.0 and DLL in the package is the
  built 2.1.27.0.

## Not verified automatically

- A MediaPortal client run could not start during this run: a parallel audit
  job held the single-instance mutex of MediaPortal (`MediaPortal.exe` from
  `C:\OpenCode\audit-full-x86` was starting/restarting). The overlay visuals
  and the focus move onto the restore button need a click/remote pass in
  MediaPortal.

## Assets

- `WorldPlaces-2.1.27.mpe1` — installer package (60,862 bytes, SHA-256
  `c21867136a7047141dca90f278150a8a54f4f638b772d572d4de55b645a75492`)
- `WorldPlaces-2.1.27.mpe1.sha256`
- `WorldPlaces-2.1.27-AnyCPU.zip` — plugin, data, skin templates with star
  textures, docs and sources (317,408 bytes, SHA-256
  `099311c9c7740124bd61c00057fb200bf9a3a9ca01f644ede22f5d844e119d9c`)
- `WorldPlaces-2.1.27-AnyCPU.zip.sha256`
