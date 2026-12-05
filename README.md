# HB9 MultiTiouner

**Receive QO-100 DATV with multiple MiniTiouners and PicoTuners at once, in your web browser.**

![HB9 MultiTiouner](docs/images/main.png)

## Why this exists

HB9 MultiTiouner grew out of my project [SDR-Tiouner](https://github.com/HB9IIU/SDR-Tiouner). Radio amateurs who own **several MiniTiouners but no wideband SDR radio** asked me for the same, or a similar, web experience. This is it: one page that shows the QO-100 wideband spectrum, receives with all your tuners at the same time, and shows every picture in your browser.

It is made by an amateur for amateurs, as a hobby. It is **free of charge and not for sale**. If anyone asks you to pay for it, please do not, and let me know.

## What it does

- Shows the QO-100 wideband spectrum (the BATC feed) with a marker for each tuner.
- **Click a signal** in the spectrum, or drag a numbered marker, to tune a tuner.
- **AutoTune** gives the stations it finds to free tuners by itself. The beacon only gets a tuner when one is spare.
- **Skip** a station: the tuner is freed and AutoTune ignores that station until it goes off air.
- Shows the pictures in the browser, with sound per tuner.
- **Double QSO:** two pictures side by side.
- **Stations heard:** a list and a timeline of the stations you received.
- **Stream out** to VLC or OBS, and **Record** every transmission.
- Signal and transport stream details per tuner.
- The BATC wideband chat.
- Tells you when a new version is released.

## What you need

- Windows 10 or 11, 64 bit
- one or more **MiniTiouner** (MiniTiouner, Express or Pro), or a **PicoTuner** (USB or Ethernet)
- the **FTDI D2XX driver** for a MiniTiouner; PicoTuner USB needs WinUSB instead. PicoTuner Ethernet uses the local network.
- Chrome or Edge (it does not work in Firefox)
- an internet connection, for the BATC spectrum and chat

## Quick start

1. Download the zip from the [Releases](../../releases) page and unzip it anywhere. It is portable: everything stays in that one folder.
2. Connect your tuners and close any other program that uses them (OpenTuner, the MiniTiouner app).
3. Start `HB9-MultiTiouner.exe`. Your browser opens at `http://127.0.0.1:47322`.
4. Check the list of detected tuners, then press **Start receiving**.

A small icon in the system tray can open the page again or quit the program.

## Settings

Press **Settings** in the header.

- **LNB frequency:** type the frequency printed on your LNB if it is not 9750 MHz.
- **Frequency offset:** **Measure offset using the beacon** measures the error of each tuner and corrects it. It takes about a minute. Run it again when you change the LNB.
- **Updates:** the check for new versions can be switched off here.

To change the RF input, the LNB power or the 22 kHz tone, copy `player.example.json` to `player.json` next to the program and edit it.

## Stream out to VLC or OBS

Press **Stream out** in the header. Each tuner gets its own address, for example `udp://@239.255.0.1:1234`. Copy it into VLC (*Media > Open Network Stream*), or into an OBS *Media Source* (untick *Local File*). Any PC on your home network can open it. If nothing arrives, allow the program through the Windows firewall for private networks.

The **Stream out** window also shows a web address for an OBS **Browser Source** on another computer, showing the whole page. It has no password, so never open these ports to the internet.

## Recording

The **Record** switch is always **off** when the program starts. When it is on, every received transmission except the beacon is saved, one folder per callsign:

```
Recordings\DK0TE\2026-10-23_18-45-12.ts
```

Recordings shorter than 10 seconds are deleted. VLC plays the files directly.

## Credits and licence

Thank you to Michel, HB9DUG, whose encouragement got me started on this version.

HB9 MultiTiouner is free software under the **GNU General Public License v3.0** (see [LICENSE](LICENSE)).

The tuner code comes from [Open Tuner](https://github.com/tomvdb/open_tuner) by Tom ZR6TG and contributors, through the QOCAST Player. Thanks also to BATC for the wideband spectrum feed and chat, and to the authors of FFmpeg and MediaMTX. All third-party parts are listed in [NOTICE.md](NOTICE.md).

## Contact

Please open an [issue on GitHub](https://github.com/HB9IIU/HB9-MultiTiouner/issues).

73, **HB9IIU**
