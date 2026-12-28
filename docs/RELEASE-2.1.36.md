# WorldPlaces 2.1.36

Rating dialog overlay fix, list rows without the rating suffix, webcam thumbnails in the list view.

## Changes

- List rows no longer append the rating to the place label. The 2.1.27 suffix
  (`Berlin, Germany  -  3 / 5`) cluttered the row; the rating stays in the
  detail block (`#WorldPlaces.LocationItemRating`, `Bewertung: 3 / 5`).
- Webcam thumbnails in the plain list view: the plugin also sets the list
  item's `IconImage` (besides `ThumbnailImage`/`IconImageBig` for thumbnail
  panel, filmstrip and coverflow) and keeps it in sync when a new image
  arrives. A `listcontrol` draws it at `itemWidth` x `itemHeight`; both
  DefaultWideHD layouts use 62x44 (row height stays the skin's `textureHeight`
  from `references.xml`).
- Rating dialog overlay: while the dialog is open the plugin now hides the
  facade layout (`GUIControl.HideControl(GetID, 50)`, restored with
  `ShowControl` when the dialog closes). `GUIFacadeControl.Render` draws its
  active layout even when the facade control itself is invisible, so a skin
  `<visible>` condition on the facade does not hide the list; the
  `GUIMessage` goes through `GUIFacadeControl.OnMessage` to the layout.
- All 27 skin layouts hide the detail labels (title, location, time, rating,
  webcam image, map) while the dialog is open via
  `+!string.equals(#WorldPlaces.RatingDialogActive,true)`. MediaPortal draws
  those labels in front of the in-window background panel, which made them
  show through the rating dialog.
- `extras\DefaultWideHD\WorldPlaces.xml` syncs with the layout file sent by
  High_Five: map zoom label `#WorldPlaces.ZoomFactor`, rating detail with
  `/5`, restore-list button 12 in the action menu, 62x44 list icons, footer
  `INFO: Overlay   REC: Refresh`.
- The rating dialog in that file failed because of two XML errors in the copy:
  the background control had
  `<visible>string.equals(#WorldPlaces.RatingDialogActive,true</visible>`
  (missing closing parenthesis, background never drawn) and the heading was
  `<label>-</label> #WorldPlaces.RatingHeading` (text outside the label,
  heading empty). Both fixed in the repository copy; the `black.png` base
  below `context_background.png` is active again so the background list
  cannot show through the rounded corners.
- `SKINNING.md` and `CHANGELOG.md` updated.

## Verified

- `csc.exe` build from `dist/build-local.rsp`: `WorldPlaces.dll` file version
  `2.1.36.0`, 126,464 bytes, SHA-256
  `2106525a3257a9b4aa95f26b969c79e6954ab14aa9baa7d618950f229dc1e2b2`.
- All 55 shipped XML files parse; the 27 skin layouts carry the new
  `RatingDialogActive` conditions (162 conditions).
- Portable MediaPortal 1.39 test (`runtime-test`, DefaultWideHD with the
  repository `extras` layout, 39-entry capitals catalog, list layout):
  - plugin 2.1.36.0 loaded, 39 webcams, 0 errors, no missing skin files;
  - list rows show the 62x44 webcam thumbnails and only `Place, Country`
    (no rating suffix), with a stored rating of 3 the detail block reads
    `Rating: 3/5`;
  - F9 opens the rating dialog: heading `Rating: Akropolis`, three stars,
    list `0 / 5` ... `5 / 5` and `No rating` with `3 / 5` highlighted; no list
    text and no detail block are visible inside the dialog panel;
  - ESC closes the dialog and the list with thumbnails and the detail block
    is visible again.
- MPE1 `WorldPlaces-2.1.36.mpe1` (67,112 bytes, 2 payload entries),
  `verify_mpe1.py` OK, manifest version 2.1.36.0, payload DLL SHA-256 equals
  the built DLL.
- ZIP `WorldPlaces-2.1.36-AnyCPU.zip` (332,516 bytes, 168 entries) contains
  the same DLL and the updated DefaultWideHD layout (byte-identical to the
  repository file).

## Assets

- `WorldPlaces-2.1.36.mpe1` -- installer package (67,112 bytes, SHA-256
  `4119cb8744a0ef1e36704930e6a301e9c0089c1d267ea1643df22f54e1dcb393`)
- `WorldPlaces-2.1.36.mpe1.sha256`
- `WorldPlaces-2.1.36-AnyCPU.zip` -- plugin, data, skin templates, docs and
  sources (332,516 bytes, SHA-256
  `afccb1a272bec27d90834da9d684401515ab693babf02097555892c40ed3fca8`)
- `WorldPlaces-2.1.36-AnyCPU.zip.sha256`
