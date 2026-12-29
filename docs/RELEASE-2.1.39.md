# WorldPlaces 2.1.39

Skin review fix: aMPed and StreamedMP layouts referenced fonts their skins do
not define.

## Changes

- `Skins\aMPed\WorldPlaces.xml` and `Skins\aMPed\WorldPlacesOverlay.xml`:
  `font10`/`font11` (also as list `font2`/`font3`) replaced by `font12`, the
  smallest font defined in aMPed `fonts.xml`. 14 lines in two files.
- `Skins\StreamedMP\WorldPlaces.xml` and `Skins\StreamedMP\WorldPlacesOverlay.xml`:
  `font10`/`font11` replaced by the skin's own `mediastream10`/`mediastream11`
  (same sizes as the former names). 14 lines in two files.
- Before the fix MediaPortal logged no error and silently used the default
  font for these controls (aMPed defines only 12/14/16/18/22, StreamedMP does
  not define `font10`/`font11`). A static skin asset check now compares every
  `<font>`, `<font1>`, `<font2>` and `<font3>` reference against `fonts.xml`.
- No C# changes. The MPE1 only carries the bumped version metadata; the
  corrected layouts are in the AnyCPU ZIP (`Skins\`), because the MPE1
  installs only the plugin DLL and the catalog data.

## Verification

- Built with `build.ps1` and packaged with `tools/build_mpe1.py`:
  `WorldPlaces.dll` 2.1.39.0, 128,512 bytes, SHA-256
  `06b681042fd510b3fe099fed058acd9e97c0ee97c2428e49f23eec0788c5f1d2`.
- `tools/verify_mpe1.py` reports OK for `WorldPlaces-2.1.39.mpe1`.
- Static asset check of `Skins\aMPed` and `Skins\StreamedMP` against their host
  skins after the fix: 0 missing textures, 0 missing fonts. The same check
  against nine host skins available locally (Titan, DefaultWideHD, TITANIUS,
  aMPed, Apollo, Backdrop, MayaHD, StreamedMP, PureVisionHD 1080) reports 0
  missing textures and 0 missing fonts for all colour layouts of this
  release.
- All 27 shipped `Skins\<name>` folders: focus/navigation check and overlap
  linter report 0 findings for `WorldPlaces.xml` and `WorldPlacesOverlay.xml`
  (standalone; host skin assets not available for all of them).
- C# source is identical to 2.1.38 apart from assembly version; the runtime
  dialog tests of 2.1.38 (Titan stock dialog, DefaultWideHD selection-dialog
  fallback) apply unchanged.

## Assets

- `WorldPlaces-2.1.39.mpe1` (`67b1fcf20a2cc9bd97c0fef38c6948685d4912ca00b02f70578d39672d105c43`)
  and `.sha256` (recommended)
- `WorldPlaces-2.1.39-AnyCPU.zip` (`8a6df24147eeac2b3f9cf2870cd3ba9b84488766b2f0bcdf3c814c875615b028`)
  and `.sha256`
