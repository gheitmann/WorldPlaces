# WorldPlaces 2.1.29

Expansion of the built-in catalog. `webcams-europe-capitals.json` now lists
53 live webcams in 32 European capitals instead of 14 webcams in 5 capitals.

## Catalog

- One live panorama per capital from the Windy webcam network
  (`images-webcams.windy.com/<bucket>/<id>/current/full/<id>.jpg`, 704x576 to
  1920x1080, refreshed continuously). 27 of the 53 entries use this source.
- Landmark, inner-city and traffic cameras:
  - Berlin (2): Rotes Rathaus, RBB-Fernsehzentrum.
  - Vienna (3): Arsenal Turm, Kronen Zeitung (both Panomax), panorama.
  - Paris (4): Tour Eiffel, Saint-Germain-des-Pres, Seine (Boulogne), panorama.
  - Rome (3): Colosseo, Piazza Venezia, panorama.
  - London (7): Trafalgar Square, Piccadilly Circus, Parliament Square, Tower
    Bridge, Waterloo Bridge South, Westminster Bridge South, Kingsway / High
    Holborn (TfL).
  - Prague (5): Prager Burg, Petrin-Aussichtsturm, Wenzelsplatz, Altstadt,
    panorama.
  - Athens (2): Akropolis, Syntagma.
  - Madrid (2): Puerta del Sol, Calle de Alcala.
  - Valletta (1): Grand Harbour.
  - San Marino (1): Altstadt.
- Capitals covered: Amsterdam, Athens, Belgrade, Berlin, Bern, Brussels,
  Bucharest, Budapest, Copenhagen, Dublin, Helsinki, Istanbul, Lisbon,
  Ljubljana, London, Luxembourg, Madrid, Monaco, Oslo, Paris, Podgorica,
  Prague, Riga, Rome, San Marino, Sarajevo, Stockholm, Tallinn, Valletta,
  Vienna, Warsaw, Zagreb.
- The Vienna KFV camera was removed (image showed mostly sky); the upper-city
  view is covered by the new Vienna panorama.

## Fix

- `EnsureMap` could throw a `NullReferenceException` inside
  `HashSet<WebcamInfo>` when MediaPortal delivered an `ItemSelected` callback
  on a worker thread while the main thread called `EnsureMap` as well. The
  pending-map set is now guarded by a lock. Seen in the portable client
  directly after loading the 53-entry catalog.

## Verified

- All 53 image URLs were fetched with the plugin user agent: HTTP 200,
  `image/jpeg`, 344x193 to 1920x1080, `Last-Modified` from the same night
  (except the two Panomax previews, which change on their own schedule).
- Contact sheets of the images were checked visually: no logo placeholders,
  no black frames, no unrelated subjects; candidates with a black or wrong
  view (Athens/Madrid/Vienna Windy duplicates, Bratislava, Skopje, Sofia,
  Vilnius, Chisinau, Nicosia, Budapest BME, Helsinki road cameras) were
  dropped.
- Portable client (`runtime-test`, MediaPortal 1.39): `WorldPlaces.dll` file
  version 2.1.29.0, log
  `WorldPlaces: loaded 53 webcam(s), 0 error(s), source=catalog:webcams-europe-capitals`,
  `facade items=53 layout=SmallIcons`,
  `media download finished, 0 error(s)`, 0 exceptions.
- MPE1 `WorldPlaces-2.1.29.mpe1` (63,142 bytes, 2 payload entries) and
  `verify_mpe1.py` OK; the catalog inside the package and the zip has 53
  entries and matches `Data/webcams-europe-capitals.json`
  (SHA-256 `88da30ce0b7e...`).
- Built DLL file version 2.1.29.0, SHA-256
  `cc62b030bebbf3970ab468b66480dc5c87ebf93ea5fa9f7d888252be51c101f1`.

## Not verified automatically

- The visual pass in MediaPortal (facade scrolling through 53 entries, map
  tiles, search/rating on the new entries) was not clicked through.

## Assets

- `WorldPlaces-2.1.29.mpe1` — installer package (63,142 bytes, SHA-256
  `76a32a0c8fe7f36a0fdb70bd1d86164ddb65beaedff03b70ca33efebf63fc978`)
- `WorldPlaces-2.1.29.mpe1.sha256`
- `WorldPlaces-2.1.29-AnyCPU.zip` — plugin, data, skin templates, docs and
  sources (320,532 bytes, SHA-256
  `fc2256d708cd12153ab3fa5d664328d1d958171bfefd834ac8327880d00a4531`)
- `WorldPlaces-2.1.29-AnyCPU.zip.sha256`
