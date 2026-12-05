# HB9 MultiTiouner

**Receive QO-100 DATV with multiple MiniTiouners and PicoTuners at once, in your web browser.**

![HB9 MultiTiouner](docs/images/main.png)

### Hardware tested

MiniTiouner USB and PicoTuner USB have been used with real receivers. Michel, HB9DUG, also tested a **MiniTiouner Pro with both USB channels** and a **PicoTuner V2 in Ethernet WinterHill mode with both channels**, individually and together. He received video using Chrome and Edge. These results cover his specific devices and setup; dual-channel MiniTiouner and PicoTuner Ethernet support remain experimental while more hardware is tested.

**Browser:** use Chrome or Edge. Firefox showed no video in Michel's test; a possible compatibility change is included but has not yet been confirmed on his setup.

For PicoTuner USB, both interfaces ("PicoTuner i2c" and "PicoTuner TS") must use the WinUSB driver (for example via Zadig). For PicoTuner Ethernet, use compatible firmware in WinterHill mode on the same local network; discovery uses UDP port 9997. Close other programs using the tuners before starting.

If you encounter a problem, please send `HB9-MultiTiouner*.log` from beside the program to **hb9iiu@gmail.com**. The logs may contain device serial numbers and local IP addresses.

## Why this exists

HB9 MultiTiouner grew out of my project [SDR-Tiouner](https://github.com/HB9IIU/SDR-Tiouner). Radio amateurs who own **several MiniTiouners but no wideband SDR radio** asked me for the same, or a similar, web experience. This is it: one page that shows the QO-100 wideband spectrum, receives with all your MiniTiouners at the same time, and shows every picture in your browser.

It is made by an amateur for amateurs, as a hobby. It is **free of charge and not for sale**. If anyone asks you to pay for it, please do not, and let me know.

## What it does

- Finds connected MiniTiouners and PicoTuners and remembers their tuner numbers. USB PicoTuners are identified by their USB connection; Ethernet PicoTuners are discovered on the local network.
- Shows the QO-100 wideband spectrum (the BATC feed) with a marker for each tuner.
- **LNB setting:** for LNBs that are not 9750 MHz, type your LNB frequency in the **Settings** window. It is applied at once and remembered.
- **Frequency offset:** measure each tuner against the beacon and apply a correction.
- **Click a signal** in the spectrum, or drag a numbered marker, to tune a tuner.
- **AutoTune** gives the stations it finds to free tuners by itself. The beacon (10491.500 MHz) only gets a tuner when one is spare.
- Shows the pictures in the browser, with sound per tuner and a small audio level meter.
- **Double QSO:** select two receivers and show their pictures side by side.
- **Stations heard:** view reception history and a timeline.
- **Stream out:** sends each tuner's video to VLC, OBS or another PC on your home network (UDP multicast).
- **Record:** saves every transmission, except the beacon, into a `Recordings` folder, one folder per callsign.
- **Transport stream info:** a card per tuner with the service name, PIDs, bitrates, codec, picture size and error counters.
- Signal details per tuner: carrier frequency, offset, MER, input power, mode.
- Reads the BATC wideband chat, and lets you write to it.
- A **Help** window with a short how-to, the credits and the licence.
- Tells you when a new version has been released on GitHub (it can be switched off).

## What you need

- Windows 10 or 11, 64 bit
- one or more **MiniTiouner** (MiniTiouner, Express or Pro), or a **PicoTuner** (see hardware notes above)
- the **FTDI D2XX driver** for a MiniTiouner; PicoTuner USB needs WinUSB instead. PicoTuner Ethernet uses the local network.
- Chrome or Edge (Firefox video is currently unreliable)
- an internet connection, for the BATC spectrum and chat

## Quick start

1. Download the zip from the [Releases](../../releases) page and unzip it anywhere. It is portable: everything stays in that one folder.
2. Connect your MiniTiouner(s) or PicoTuner(s) and close any other program that uses them (OpenTuner, the MiniTiouner app).
3. Start `HB9-MultiTiouner.exe`. Your browser opens at `http://127.0.0.1:47322`.
4. Check the list of detected tuners, then press **Start receiving** or wait for automatic start.

The local page opens on the Windows PC. A small icon in the system tray can open it again or quit the program.

## OBS Browser Source on another computer

The program exposes the existing page on private IPv4 network addresses. Open **Stream out** to find the available URLs, then add `?obs=1` to the address for an OBS **Browser Source** showing the spectrum and receiver cards, for example `http://192.168.0.5:47323/?obs=1`. Start reception from the normal page first. Use a viewport size that suits your OBS scene. The Windows PC and the tuners must remain running, and the computers must be on the same network.

Windows Firewall may need to allow the app and MediaMTX on the private network: TCP 47323 (page), TCP 18889 and UDP 18190 (browser video). The page has no password: anyone who can reach it can view and control the receivers. Do not expose these ports to the internet. The app exits after the last page closes, including an OBS browser source.

The Browser Source workflow has not yet been verified from a separate Linux OBS computer. Individual tuner streams remain available through the Media Source method below.

## Stream out to VLC or OBS

Press **Stream out** in the header. Each tuner gets its own address, for example `udp://@239.255.0.1:1234`. Copy it into VLC (*Media > Open Network Stream*), or the OBS line into an OBS *Media Source* (untick *Local File*). Any PC on your home network can open the same address.

If OBS stays black on another computer (a Mac, for example), type that computer's address into the field in the panel and copy the address again. If nothing arrives, allow the program through the Windows firewall for private networks.

## Recording

The **Record** switch next to AutoTune is always **off** when the program starts. When it is on, every transmission that a tuner is locked on is saved, except the beacon:

```
Recordings\DK0TE\2026-10-23_18-45-12.ts
```

The callsign is taken from the service name of the station. If there is none, the folder is called `NOCALLSIGN`. Recordings shorter than 10 seconds are deleted. The files are raw transport streams, so VLC plays them directly.

## Optional settings

**LNB frequency:** press **Settings** in the header and type the frequency printed on your LNB (many use 9750 MHz). It is applied at once to all tuners and remembered. The window tells you if the value cannot work with the QO-100 band.

**Frequency offset:** in the same window, **Measure offset using the beacon** measures the frequency error of each tuner. Every tuner is tuned away and back to the beacon (10491.500 MHz) four times, and the readings are averaged. The correction is saved for each tuner (by its USB serial number) and added to every frequency it receives. Press *Start receiving* first. It takes about a minute, the tuners go back to what they were doing afterwards, and AutoTune and recording pause meanwhile. Run it again whenever the LNB has changed or is warming up. A correction that is clearly too large, or readings that disagree, are refused with a message.

**Updates:** a little after it starts, and then once a day, the program asks GitHub whether a newer version has been released. If so, a bar appears under the header with a link to the download page; "Later" hides it for that version. Only the list of versions of this program is asked for, and nothing about you or your radio is sent. You can switch the check off in **Settings**.

Copy `player.example.json` to `player.json` next to the program to change the RF input, the LNB power or the 22 kHz tone. Without that file the defaults are used.

The program creates a few small files next to itself: `settings.json`, `tuner-numbers.json`, `autotune.json`, `streamout.json`, `Recordings\` and log files.

## Build it yourself

You need the .NET SDK and the .NET Framework 4.7.2 targeting pack.

```powershell
dotnet build .\HB9-MultiTiouner.csproj -c Release
```

The video of each tuner goes through FFmpeg and MediaMTX, which are not stored in this repository. Put `ffmpeg.exe` and `mediamtx.exe` into `tools\ffmpeg\` and `tools\mediamtx\` (the release zip already contains them). See [NOTICE.md](NOTICE.md) for versions and sources.

`tests\Check-AutoTune.ps1` (PowerShell 7) checks the AutoTune decisions.

## Credits and licence

Thank you to Michel, HB9DUG, whose encouragement got me started on this version.

HB9 MultiTiouner is free software under the **GNU General Public License v3.0** (see [LICENSE](LICENSE)).

The tuner code comes from [Open Tuner](https://github.com/tomvdb/open_tuner) by Tom ZR6TG and contributors, through the QOCAST Player. Thanks also to BATC for the wideband spectrum feed and chat, and to the authors of FFmpeg and MediaMTX. All third-party parts are listed in [NOTICE.md](NOTICE.md).

## Contact

Open an issue on GitHub, or write to **hb9iiu@gmail.com**.

73, **HB9IIU**
