# WorldPlaces 2.1.40

Skin layout fix: the `Aktualisieren` refresh button label was clipped on the
right in all 27 shipped skin layouts.

## Changes

- All 27 `Skins\<name>\WorldPlaces.xml` files: button id 9 `Aktualisieren`
  changed from 220 px to 260 px width. With the default button style
  (`textXOff` 32, doubled to 64 px by the default margin) the old button left
  only 156 px for the label, which shortened the label; 260 px leaves 196 px.
- Buttons following in the same row moved right by 40 px to keep the 10 px
  gaps: zoom id 5 `posX` 1000 -> 1040, search id 10 1230 -> 1270, rating
  id 11 1460 -> 1500. The last button now ends at x 1720, inside the
  1920 px layout area.
- No C# changes. The MPE1 only carries the bumped version metadata; the
  corrected layouts are in the AnyCPU ZIP (`Skins\`), because the MPE1
  installs only the plugin DLL and the catalog data.
- `extras\DefaultWideHD\WorldPlaces.xml` is not one of the 27 shipped skin
  layouts and was not changed.

## Verification

- Visual matrix with the isolated portable client on Titan, English and
  German, 1920x1080 and 1280x720 (`mp-tools\layout-audit\vistest.py`):
  4 runs, 12 screenshots, `errors: none`. `Aktualisieren` is complete and
  un-clipped at both resolutions and in both languages; all seven row labels
  are separated and no longer clipped. The same matrix was used to find the
  defect before the change.
- Skin layout linter over all 27 `Skins\<name>` folders: 54 windows, 675
  controls, 0 findings. The only two reported entries are the host include
  `aMPed.settings.xml` in the aMPed `WorldPlaces.xml` and
  `WorldPlacesOverlay.xml`, which belongs to the aMPed host skin and is not
  part of this repository.
- Fixture regression suite `mp-tools\tests\test_skin_tools.py`:
  61 checks, 0 failures.
- Built with `build.ps1` and packaged with `tools/build_mpe1.py`:
  `WorldPlaces.dll` 2.1.40.0, 128,512 bytes, SHA-256
  `f9b221ef668ba57e8162e1f7777ebd3f9092379a4b3ddf26b3ef9bb70d0dcf9c`.
- `tools/verify_mpe1.py` reports OK for `WorldPlaces-2.1.40.mpe1`.

## Assets

- `WorldPlaces-2.1.40.mpe1` (`e4fe6e7c55f93b28c5c74d7d43f8196e6cec70207f6ae3ccb070456a0cb83964`)
  and `.sha256` (recommended)
- `WorldPlaces-2.1.40-AnyCPU.zip` (`a6b735888e2455c43bafd8eb363cb506d21a6c9b2dee084aca5454f5aadf74a6`)
  and `.sha256`
