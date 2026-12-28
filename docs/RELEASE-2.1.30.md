# WorldPlaces 2.1.30

Optional Windy Webcams API source. The plugin can now load its webcam list at
runtime from the Windy Webcams API v3 (webcams.travel, the largest curated
webcam repository) instead of relying on hand-maintained catalogs.

## Windy Webcams source

- New list entry `Windy Webcams (windy.com)` in the plugin configuration.
- Requests `https://api.windy.com/webcams/api/v3/webcams` with the header
  `x-windy-api-key` (the key comes from a free account at
  https://api.windy.com/webcams and is stored in MediaPortal.xml like the
  other settings; it is not shipped with the package).
- Query: `limit` (1–50, sorted by popularity), `include=images,location,urls`,
  `lang=en`, optional `countries` (up to ten ISO codes, empty = worldwide).
- Response mapping: title, city (region fallback), country, coordinates,
  best available image size (preview, full, thumbnail, icon), source URL
  `https://www.windy.com/webcams/<id>`; inactive webcams and entries without
  image are skipped; API errors (for example HTTP 401) are reported in the
  status line.
- Free tier: image URLs carry tokens that expire after about ten minutes, so
  the list is fetched again on every window open and the refresh timer reloads
  at most every nine minutes; `#WorldPlaces.ListName` and the status line show
  the required courtesy line `Webcams provided by windy.com` while the source
  is active.

## Settings dialog

- List combo carries the new entry between the built-in catalogs and the own
  lists; the source fields (Windy API key, countries, limit) sit in the
  "Sources and options" box below the JSON fields; the dialog is 86 px taller
  than in 2.1.29.

## Verified

- Reflection probe against `dist\WorldPlaces.dll` (ALL PASS):
  `NormalizeCountries` (upper case, drops invalid/duplicate codes, 10 code
  cap), `BuildWindyUrl` (limit clamp, URL encoding of `DE,AT`), `ParseWindy`
  with a sample payload (preview picked over full/icon, detail URL, region and
  webcamId fallbacks, inactive and image-less entries skipped, title fallback),
  API error payload and broken JSON, settings normalization for
  `listSource=windy`, missing key message, live 401 from api.windy.com,
  settings dialog contains the Windy list entry and the three fields.
- Portable client (MediaPortal 1.39, `runtime-test`): `WorldPlaces.dll` file
  version 2.1.30.0; with `listSource=windy` and an invalid key the log shows
  `WorldPlaces: loaded 0 webcam(s), 1 error(s), source=windy:Webcams provided by windy.com (own)`,
  no exception; with `listSource=catalog` it still loads 53 webcams,
  `media download finished, 0 error(s)`.
- MPE1 `WorldPlaces-2.1.30.mpe1` (65,963 bytes, 2 payload entries),
  `verify_mpe1.py` OK; built DLL SHA-256
  `c763f9c1ffaae24ea5d689306cad066b9b28f513ca412d15553ff1979462f8d3`.

## Not verified automatically

- A successful load with a real Windy API key (no key available in this run);
  the request URL, header, JSON mapping and error handling are covered by the
  probe and the live 401 response from api.windy.com.
- Visual pass through the taller settings dialog in MediaPortal
  Configuration.

## Assets

- `WorldPlaces-2.1.30.mpe1` — installer package (65,963 bytes, SHA-256
  `f76dab8374a8354ffc55a55165497c585c7c4c617799cf27ee8eac073c47966c`)
- `WorldPlaces-2.1.30.mpe1.sha256`
- `WorldPlaces-2.1.30-AnyCPU.zip` — plugin, data, skin templates, docs and
  sources (327,101 bytes, SHA-256
  `6e0d499fab9c3209d3576d2127bcab58b5b4c4d46d9a9e582d5a50d6d6b2243d`)
- `WorldPlaces-2.1.30-AnyCPU.zip.sha256`
