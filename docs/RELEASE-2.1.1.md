# WorldPlaces 2.1.1

Skin and input fixes from catavolt's review.

## Facade instead of a text list

Control 50 is now a `facadeview` in every shipped skin:

- **Thumbnail panel** (default) – image tiles with title, place and rating
- **Filmstrip**
- **Cover flow**

The plain `listcontrol` could only show text. The facade uses the downloaded
webcam image as `ThumbnailImage` and `IconImageBig`, so every layout shows a
preview.

Button 4 ("Ansicht") cycles the three layouts. Skins without a facade keep the
old Images/List/Map behaviour.

## Left/right no longer switch the webcam

The plugin consumed `ACTION_MOVE_LEFT` and `ACTION_MOVE_RIGHT` globally for
webcam switching, so the focus could never leave the facade. Both actions now
fall through to the skin: every facade child declares `<onleft>2</onleft>` and
`<onright>2</onright>`, and the focus moves from the facade to the buttons as in
the original plugin.

`ChangeWebcam()` was removed with the binding; the webcam menu (button 2) and
the facade itself remain the ways to change the camera.

## Skins

Patched: Apollo, Backdrop, DefaultWideHD, Generic, PureVisionHD 1080,
PureVisionHD 1080 XMAS 2025, Titan.

Each facade child is 400x700 at 80/120, matching the previous list position, so
the rest of the layout is unchanged.

## Verification

- Built `WorldPlaces.dll` 2.1.1.0, AnyCPU.
- Client test with a local JSON source (5 webcams): `WorldPlaces: loaded 5
  webcam(s), 0 error(s)` and `facade items=5 layout=SmallIcons`; the facade
  renders the five image tiles.
- Left twice moves the focus to the "Ort..." button while the selected webcam
  stays the same – the reported navigation problem is gone.
- Filmstrip renders when selected (checked with Filmstrip as the default).
- MPE1 probe: `installable=17`, `plugins/Windows/WorldPlaces.dll` and
  `skin/Backdrop/WorldPlaces.xml` installed, clean uninstall.

## Known limitation

- Cover flow is configured but was not captured in a screenshot; the skin
  geometry (400 px column) makes it narrow by design. Per-skin tuning is
  welcome – the layouts are ordinary facade children.
