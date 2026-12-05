"""Simulate a two-channel PicoTuneWH receiver for local development, not RF reception."""
import argparse
import re
import select
import socket
import time
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--host', default='127.0.0.1', help='local simulator IPv4 address')
parser.add_argument('--base', type=int, default=9900)
parser.add_argument('--broadcast-target', default='127.0.0.1', help='discovery destination; use broadcast for another PC')
parser.add_argument('--sample', type=Path, default=Path(__file__).with_name('pico-sample.ts'))
args = parser.parse_args()
if not args.sample.is_file():
    parser.error('Generate tests/pico-sample.ts with the command in tests/PICO-EMULATOR.md')
sample = args.sample.read_bytes()
if not sample or len(sample) % 188:
    parser.error('Sample must contain complete 188-byte MPEG-TS packets')
sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
sock.setsockopt(socket.SOL_SOCKET, socket.SO_BROADCAST, 1)
sock.bind((args.host, 0))
commands = []
for channel in (1, 2):
    endpoint = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    endpoint.bind((args.host, args.base + 20 + channel))
    commands.append(endpoint)
state = {1: None, 2: None}
positions = {1: 0, 2: 0}
print(f'Pico simulator {args.host}, base {args.base}; Ctrl+C to stop', flush=True)
next_broadcast = next_status = next_ts = 0.0
try:
    while True:
        now = time.monotonic()
        if now >= next_broadcast:
            message = (f'PicoTuner Broadcast\nPico Serial SIMULATOR01\nIP Address {args.host}\n'
                       f'Board type PicoTuner simulator\nSoftware simulator\nMode WinterHill\nBase IP Port {args.base}\n')
            sock.sendto(message.encode('ascii'), (args.broadcast_target, 9997))
            next_broadcast = now + 0.5
        if now >= next_status:
            for channel, tuned in state.items():
                if not tuned:
                    continue
                status = (f'$0,{args.base % 100 + channel}\n$1,DVB-S2\n$9,{tuned[1]*1000}\n'
                          '$12,8.9\n$18,4\n').encode('ascii')
                sock.sendto(status, (tuned[0], args.base + 1))
            next_status = now + 0.5
        if now >= next_ts:
            for channel, tuned in state.items():
                if not tuned:
                    continue
                position = positions[channel]
                # Send seven packets per datagram and wrap on an MPEG-TS packet boundary.
                chunk = sample[position:position + 1316]
                if len(chunk) < 1316:
                    chunk += sample[:1316 - len(chunk)]
                positions[channel] = (position + 1316) % len(sample)
                sock.sendto(chunk, (tuned[0], args.base + 40 + channel))
            next_ts = now + 0.005
        for endpoint in select.select(commands, [], [], .003)[0]:
            payload, sender = endpoint.recvfrom(2048)
            text = payload.decode('ascii', errors='replace').strip()
            channel = commands.index(endpoint) + 1
            parameters = dict(re.findall(r'([a-z]+)\s*=\s*([\w.]+)', text.lower()))
            expected = args.base % 100 + channel
            if parameters.get('rcv') == str(expected) and all(k in parameters for k in ('freq','offset','srate','fplug')):
                state[channel] = (sender[0], int(parameters['srate']))
                print(f'CH {channel} from {sender[0]}: {text}', flush=True)
            else:
                print(f'Ignored invalid command: {text}', flush=True)
except KeyboardInterrupt:
    pass
finally:
    sock.close()
    for endpoint in commands:
        endpoint.close()
