# WorldPlaces 2.1.44

Removes the MediaPortal core error `No translation found for id 179811` from the log when the rating dialog opens; `#currentmodule` now carries the plugin name.

## Changes

- `WorldPlacesRatingDialog` overrides `GetModuleName()`. MediaPortal's
  `GUIDialogWindow` (through `GUIInternalWindow.GetModuleName`) fills
  `#currentmodule` from the core language files with id `100000 + window id`;
  for window 79811 that is 179811, which does not exist, so every open logged
  `[Error] No translation found for id 179811` in `MediaPortal.log`. The dialog
  now returns `World Places` and the lookup (and its error line) is gone.
- `WorldPlacesWindow` and `WorldPlacesOverlayWindow` override
  `GetModuleName()` the same way, so `#currentmodule` is `World Places` instead
  of an empty string while the plugin is open (`GUIWindow` returns an empty
  string by default). No skin needs a change; the shipped layouts do not bind
  `#currentmodule`.

## Verification

- Built with `csc.exe` (same sources and references as `build.ps1`):
  `WorldPlaces.dll` 2.1.44.0, 127,488 bytes, SHA-256
  `11e28fa35433e0031b9f57ff3e0d7b839acd0cd9558fe852622a37b7fca05e45`.
- Reflection probe against the built DLL: `GetModuleName` overridden on all
  three window classes and returning `World Places` (3/3).
- Fixture regression suite `mp-tools\tests\test_skin_tools.py`: 61 checks,
  0 failures.
- `tools\verify_mpe1.py`: OK (2 files, AnyCPU, 2 payload entries).
- Client check (no `No translation found for id 179811` in `MediaPortal.log`
  after opening and closing the rating dialog) queued as GUI test `gui-0004`.

## Assets

- `WorldPlaces-2.1.44.mpe1`
  (`e16830d4917d874540b46aa00cfa36bfb8e46e542ff11bb88bf61a0b0900f5d3`)
  and `.sha256` (recommended; plugin DLL and catalog data only)
- `WorldPlaces-2.1.44-AnyCPU.zip`
  (`607d044fd34f44a94f2faef6e58214458f565d2765dac53b1645ba6facde5175`)
  and `.sha256` (all 27 skin layouts, Data and the plugin DLL)
