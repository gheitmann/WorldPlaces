# Changelog

## 2.1.0 – 2026-12-10

### Fixed

- Webcam images and OpenStreetMap tiles are downloaded on a worker thread and
  published back to the UI thread with `GUIWindowManager.SendThreadCallback`.
  Previously the client froze while a webcam host was slow or unreachable.
- HTTP requests now time out after 15 seconds instead of waiting for the
  operating system TCP timeout.
- A load that is still running when the window closes no longer touches the
  destroyed window.

### Added

- Log line `WorldPlaces: loaded N webcam(s), X error(s), source=...` for
  support requests.
- `packaging/mpe1.json` and `tools/build_mpe1.py` / `tools/verify_mpe1.py`, so
  the package is built from the repository like the other plugins.

### Changed

- The window opens immediately and shows `Lade Webcams...` /
  `Loading webcams...` until the first result arrives.
