# WorldPlaces 2.1.2

Two wishes from catavolt for the new action menu and the facade.

## "Ansicht" opens a dialog with the available facades

Button 4 no longer cycles blindly. It lists the layouts the skin actually
provides and applies the choice:

- Thumbnail panel
- Filmstrip
- Cover flow

Detection uses `GUIFacadeControl.IsNullLayout`, so a skin that ships only one or
two layouts only offers those. Skins without a facade keep the old
Images/List/Map behaviour.

## Double click on a tile opens the overlay

A double click (two clicks on the same tile within 700 ms) activates the
fullscreen overlay (window 79810), so INFO/F3 is no longer required. A single
click still just selects the webcam. F3 keeps working for people who are used
to it.

## About the collapsing action menu

The action menu is skin XML, not plugin logic: the menu hides as soon as the
focus leaves it. In the attached `action menu worldplaces.xml` every button
carries `<onright>50</onright>` back to the facade, and the group is visible
only with `!Control.HasFocus(50)+!topbar.focused`. Two things make it collapse
while moving down:

- `<type>actiongroup</type>` is the mouse-hover bar; with remote keys it ends
  when the focus leaves the group rectangle.
- the buttons have `<ondown>` chains but no `<onup>`; pressing up/down can move
  the focus out of the group between 3 and 4.

Options for the skin (no plugin change needed):

1. Use a normal `<type>group</type>` with the buttons and drive its visibility
   from a property, e.g. `[Control.HasFocus(2)|Control.HasFocus(3)|Control.HasFocus(4)|Control.HasFocus(9)]`.
2. Or keep the actiongroup and add `<onup>` to button 2 (`<onup>9</onup>`) and
   `<ondown>`/`<onup>` on all four, plus `<onleft>` back to 50.

## Verification

- `WorldPlaces.dll` 2.1.2.0, AnyCPU, compiled without warnings/errors.
- MPE1 `WorldPlaces-2.1.2.mpe1` built from `packaging/mpe1.json`
  (35.437 bytes, sha256 `d2de6d9550845b90bee794a9b4595b2e01eed1f27c0481693bdf9d2d2426adf5`),
  ZIP `WorldPlaces-2.1.2-AnyCPU.zip`
  (sha256 `5c96c1408264679995eef1d547df3b336c7b030639eefc13d93aff12e5a0a984`).

## Not verified

- No client run for this build: the change was compiled, but the facade dialog
  and the double click were not clicked through in a running MediaPortal.
  Please test both, especially that a double click still selects the tile you
  mean.
