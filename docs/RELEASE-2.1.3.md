# WorldPlaces 2.1.3

Two follow-ups from catavolt after 2.1.2: `<defaultcontrol>50</defaultcontrol>`
was ignored, and the focus got lost on the way from "Karte an/aus" to
"Ansicht".

## Focus on the facade after the load

The webcams are fetched on a worker thread. When MediaPortal applies
`<defaultcontrol>` during `OnPageLoad`, control 50 (the facade) is still empty,
so the focus cannot be placed there and stays on whatever control came first.

The plugin now moves the focus to the facade once the first result set has been
filled in: `GUIControl.FocusControl(GetID, 50)` plus the existing selection of
the first item. It happens once per page load, so a timer refresh never pulls
the focus out of the menu buttons. A log line records it:

```
WorldPlaces: focus moved to facade 50 after first load (<n> items)
```

## Duplicate control id 4

Every shipped skin used id 4 twice: the header label (place/date) and the
"Ansicht" button. MediaPortal resolves controls by id and takes the first
match, so a focus request for id 4 could land on a label. The header label is
now id 6 in all seven skins; the button keeps id 4 because the plugin handles
`OnClicked(4)`.

## Shipped skins

`<defaultcontrol>` is 50 in all seven skins, so opening WorldPlaces starts on
the first webcam instead of the menu buttons.

## Verification

- `WorldPlaces.dll` 2.1.3.0, AnyCPU, compiled with `csc.exe` (no errors); the
  log string and the version resource are present in the binary.
- All seven `WorldPlaces.xml` parse as XML; no duplicate ids besides the facade
  children (which share the facade id by design) and the `id 0` background
  images.
- `WorldPlaces-2.1.3.mpe1`: 17 payload entries, `verify_mpe1.py` reports `OK`;
  the packaged skins contain header id 6 and `defaultcontrol` 50.
- SHA256:
  - `WorldPlaces-2.1.3.mpe1` `22073fc73c81b901062147bd7539660afb42648988b3f4ad08b74d462504d569`
  - `WorldPlaces-2.1.3-AnyCPU.zip` `c4a275c8710a17b9ce2d51a5ccc449c8481d9c9c45eb6cd1761cad155127fd78`
- No client run for this build yet; the focus change needs a check in the
  client with a skin whose `<defaultcontrol>` is 50.
