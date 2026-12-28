# WorldPlaces 2.1.33

The current map zoom level is now available as a ready-made, translated label:
`#WorldPlaces.ZoomFactor` shows e.g. `Zoom-Faktor 12x` / `Zoom factor 12x` and
updates on every zoom step, so a skin can place one label and no longer compose
the text from the level number itself.

## Changes

- New label property `#WorldPlaces.ZoomFactor`: translated zoom factor with the
  active level, e.g. German `Zoom-Faktor 12x`, English `Zoom factor 12x`
  (34 MediaPortal languages, unknown languages fall back to English). It is set
  when the window opens and refreshed by every zoom step (control 5, click on
  the map, OK in the enlarged map); it stays valid while the overlay shows the
  map.
- New translated prefix property `#WorldPlaces.TranslationZoomFactor`
  (`Zoom-Faktor` / `Zoom factor`) without the level, for skins that compose
  their own text with `#WorldPlaces.MapZoom`.
- Existing properties are unchanged: `#WorldPlaces.MapZoom` (level 10 to 16),
  `#WorldPlaces.MapZoomStep` (`3 / 7`), `#WorldPlaces.OverlayZoom` (`Zoom 12`),
  `#WorldPlaces.TranslationZoomMap` (`Kartenzoom` / `Map zoom`), and the alias
  `#WorldPlaces.TranslationZoom`.
- No skin template changes; `SKINNING.md`, `README.md` and `CHANGELOG.md`
  document the new properties.

## Verified

- `csc.exe` build from `dist/build-local.rsp`: `WorldPlaces.dll` file version
  `2.1.33.0`, 126,464 bytes, SHA-256
  `c39ace4c302258122cdcc086953f9d1cf975074e9d38b067111478ae36362a93`.
- Reflection probe against the built DLL: `AssemblyVersion` 2.1.33.0, methods
  `TranslateZoomFactor` and `FormatZoomFactor` present, `ZoomFactorLabels` has
  34 entries; `FormatZoomFactor` returns `Zoom-Faktor 12x` (de, level 12),
  `Zoom-Faktor 16x` (de, level 16), `Zoom factor 12x` (en, level 12) and
  `Facteur de zoom 10x` (fr, level 10); an unknown language falls back to
  `Zoom factor`; `TranslateZoomMap` still returns `Kartenzoom` / `Map zoom`.
- MPE1 `WorldPlaces-2.1.33.mpe1` (67,032 bytes, 2 payload entries),
  `verify_mpe1.py` OK, manifest version 2.1.33.0, payload DLL SHA-256 equals
  the built DLL; ZIP `WorldPlaces-2.1.33-AnyCPU.zip` (331,261 bytes, 168
  entries) contains the same DLL and the updated docs, all 27 skin XMLs
  unchanged with control 13.

## Not verified automatically

- Visual and remote-control pass in MediaPortal: a skin label on
  `#WorldPlaces.ZoomFactor` and the refresh while stepping through the zoom
  levels 10 to 16.

## Assets

- `WorldPlaces-2.1.33.mpe1` — installer package (67,032 bytes, SHA-256
  `3eb107a44857b896ee33cd2e2f74686188da607dee5352bd0265dd0fde0b24ba`)
- `WorldPlaces-2.1.33.mpe1.sha256`
- `WorldPlaces-2.1.33-AnyCPU.zip` — plugin, data, skin templates, docs and
  sources (331,261 bytes, SHA-256
  `4b597983dec9a68ffe1151383a7a8a1f0b6b17825dcd3548d904b38d68a0922f`)
- `WorldPlaces-2.1.33-AnyCPU.zip.sha256`
