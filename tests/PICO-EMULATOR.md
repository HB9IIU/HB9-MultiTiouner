# PicoTuner Ethernet simulator

Create the isolated environment with `python -m venv .venv-pico-test`. It uses only Python's standard library.

Generate a test transport stream once from the bundled FFmpeg:

```powershell
.\tools\ffmpeg\ffmpeg.exe -f lavfi -i testsrc=size=640x360:rate=25 -f lavfi -i sine=frequency=1000 -t 5 -c:v mpeg2video -c:a mp2 -f mpegts -y tests\pico-sample.ts
```

Run `.\.venv-pico-test\Scripts\python.exe tests\pico_ethernet_simulator.py`, then launch the app. The simulator runs on loopback and advertises two simulated channels. It logs tune commands and sends test video and simulated lock status. It does not simulate RF or validate firmware timing. Stop it with Ctrl+C.

For another PC, use `--host` with the simulator computer's local IPv4 address and `--broadcast-target` with the subnet broadcast address. Allow UDP through the firewall. The app and simulator must not both bind the same command port on the same address.
