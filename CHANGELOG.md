# Changelog

## 0.4.0

- AV1: pictures sent as AV1 are shown (the transport stream is converted for the browser; ported from QOCAST and Open Tuner). FFmpeg is now built with the dav1d AV1 decoder.

## 0.3.0

- Add experimental PicoTuner Ethernet discovery and reception in WinterHill mode, and dual-channel MiniTiouner Pro support. Michel HB9DUG tested both channels of each device, separately and together, with video in Chrome and Edge. Thank you, Michel, for your help and testing!
- Add Double QSO view and stations-heard history.
- AutoTune: a Skip button on a tuner frees it and ignores that transmission until it goes off air; skipped signals are greyed out on the spectrum (click one to tune it again).
- Improve AutoTune detection and add an adjustable threshold.
- Improve frequency-offset settings, signal details, receiver cards, chat (opens faster) and startup dialogs.
- Clear the previous station identity when retuning.
- Improve diagnostic logs and detect MediaMTX port conflicts at startup.
- Firefox video did not work in Michel's test. A possible compatibility improvement is included but still needs verification; Chrome or Edge are recommended.

## 0.2.0

- PicoTuner support (experimental): both tuners of a PicoTuner, and several PicoTuners at once. Tested with PicoTuner emulators only, not yet with real hardware.
- The page can show the QO-100 band plan as faint bars under the spectrum (switch "Band plan", on by default).
- The header says "N of M tuners connected", with how many MiniTiouners and PicoTuners.

## 0.1.0 (first release)

First public version of HB9 MultiTiouner.

- Several MiniTiouners at once, each numbered by its USB serial number.
- LNB frequency setting for LNBs that are not 9750 MHz (Settings window).
- Frequency calibration on the beacon, one correction per tuner.
- Tells you when a newer version is on GitHub (a bar under the header; it can be switched off in Settings).
- QO-100 wideband spectrum (BATC) with click-to-tune and draggable tuner markers.
- AutoTune, with the beacon only on a spare tuner.
- Video and sound in the browser, with an audio level meter per tuner.
- Stream out: UDP multicast per tuner, for VLC, OBS or other PCs.
- Record: every transmission except the beacon, one folder per callsign. Always off at start.
- Transport stream info card per tuner (service, PIDs, bitrates, codec, picture size, errors).
- BATC wideband chat.
- Help / About window.
- MiniTiouner devices only. PicoTuner support is in preparation.
