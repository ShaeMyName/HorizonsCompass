# Changelog

## 1.0.1 — 2026-12-28

- Open settings through the game UI without relying on Pulsar's removed screen helpers.
- Keep settings and diagnostics separate for each game data directory. See the README to transfer existing preferences.
- Calculate cockpit GPS bearings from the vehicle so nearby markers stay put when the camera orbits.
- Skip repeated HUD redraws while the compass is hidden or outside natural gravity.

## 1.0.0 — 2026-12-27

- Added a planetary HUD compass with separate on-foot and cockpit ribbons.
- Kept the cockpit marker aligned with the vehicle while the numerical bearing and pitch follow the camera.
- Added GPS diamonds, whole-degree readouts and a zero pitch reference at the local horizon.
- Added adjustable scale, width, offset, opacity, colors and visibility.
- Added settings through Pulsar and Ctrl + Shift + F8, plus a configurable compass toggle.
- Added automatic local preference saving and a restore-defaults control.
