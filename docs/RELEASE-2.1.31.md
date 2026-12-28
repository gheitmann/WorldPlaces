# WorldPlaces 2.1.31

The built-in catalog `webcams-europe-capitals.json` now uses free direct image
sources only. All 27 entries that pointed at the inofficial Windy image CDN
(`images-webcams.windy.com`) were replaced or removed. The optional Windy
Webcams API source from 2.1.30 stays as the way to get a worldwide list with a
free key.

## Catalog

- 39 webcams in 16 capitals: Athens, Berlin, Budapest, Helsinki, Ljubljana,
  London, Madrid, Paris, Prague, Riga, Rome, San Marino, Stockholm, Valletta,
  Vienna, Zagreb.
- Kept free cameras: Berlin (berlin.de, 2), Vienna (Panomax, 2), Paris
  (SkylineWebcams embed 2, webcam-hd.fr 1), Rome (Vedetta, 2), London (TfL
  JamCam, 7), Prague (worldcamera.net 3, SkylineWebcams 1), Athens
  (SkylineWebcams, 2), Madrid (SkylineWebcams, 2), Valletta (SkylineWebcams,
  1), San Marino (SkylineWebcams, 1).
- New free direct sources:
  - Stockholm: Trafikverket inner-city cameras (Centralbron, Sveavägen,
    Trafikplats Karlberg at 1280x720/1920x1080 fullsize, Götgatan/Ringvägen).
  - Helsinki: Fintraffic Digitraffic weather cameras Ruoholahti, Munkkiniemi,
    Pakila (1280x720).
  - Riga: webcam.riga.lv Ratslaukums (1024x768).
  - Ljubljana: DARS cameras Šentvid Nord/Süd and Povodje (640x480).
  - Zagreb: livecamcroatia.com Ban Jelačić Square (2035x672).
  - Budapest: BME Danube waterfront (3840x2160).
- Capitals that only had a Windy panorama were left out: Amsterdam, Belgrade,
  Bern, Brussels, Bucharest, Copenhagen, Dublin, Istanbul, Lisbon, Luxembourg,
  Monaco, Oslo, Podgorica, Sarajevo, Tallinn, Warsaw. They remain reachable
  through the Windy Webcams API source (free key).
- Checked and rejected during research: SkylineWebcams static posters (old
  Last-Modified), verkeerscentrum.be snapshots (HTTP 403), worldcam.pl CDN
  (HTTP 403), RWS camera API (streams only), Vegvesen Oslo (service shut down),
  Tallinn city camera (YouTube), Warsaw webcamera.pl (stale poster).

## Verified

- All 39 image URLs fetched with the plugin user agent: HTTP 200, image/jpeg,
  344x193 to 3840x2160, Last-Modified from the same night except the two
  Panomax previews (they refresh on their own schedule).
- Catalog in ZIP and MPE1: 39 entries, 0 Windy URLs
  (SHA-256 `4bb5b7fc7a40...`).
- Portable client (MediaPortal 1.39, `runtime-test`): `WorldPlaces.dll` file
  version 2.1.31.0, log
  `WorldPlaces: loaded 39 webcam(s), 0 error(s), source=catalog:webcams-europe-capitals`,
  `facade items=39`, `media download finished, 0 error(s)`, 0 exceptions; 39
  images downloaded into the plugin cache.
- MPE1 `WorldPlaces-2.1.31.mpe1` (65,528 bytes, 2 payload entries),
  `verify_mpe1.py` OK; built DLL SHA-256
  `b2371d95c975d53f247e9167116c0b688dd71c52a950e03d3e12e40f7db77581`.
- Reflection probe from 2.1.30 still applies to the Windy source (code
  unchanged except the catalog data, README, CHANGELOG and version numbers).

## Not verified automatically

- Visual pass through the 39 entries in MediaPortal (facade, map, search on
  the new Stockholm/Helsinki/Riga/Ljubljana/Zagreb/Budapest entries).

## Assets

- `WorldPlaces-2.1.31.mpe1` — installer package (65,528 bytes, SHA-256
  `b8d4f43c3a34d604800f272f22ad97466ee68a8cd59a693b222a03a7c7acda53`)
- `WorldPlaces-2.1.31.mpe1.sha256`
- `WorldPlaces-2.1.31-AnyCPU.zip` — plugin, data, skin templates, docs and
  sources (326,815 bytes, SHA-256
  `ca4d3f52e0f09f70d1418a899ef0118960aa12f8a511db973325f963b201237b`)
- `WorldPlaces-2.1.31-AnyCPU.zip.sha256`
