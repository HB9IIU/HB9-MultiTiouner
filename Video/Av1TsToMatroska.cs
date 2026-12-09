using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace QocastPlayer.Video
{
    // AV1 in a transport stream, for the browser picture. GPL-3.0-or-later.
    //
    // FFmpeg's MPEG-TS demuxer does not read AV1 (it reports the picture as "data": sound, no picture), also not with
    // the AV01 label. FFmpeg muxes AV1 as private data (stream type 0x06): every video PES is one temporal unit of
    // OBUs with size fields, the audio is ADTS AAC (stream type 0x0F). This class reads that stream and writes it as
    // Matroska (segment and clusters of unknown size), which FFmpeg reads live.
    //
    //     var converter = new Av1TsToMatroska();
    //     foreach (block in transport stream) { var chunks = converter.Push(block); ... converter.Decision ... }
    //
    // Only an AV1 stream is touched; for any other stream Decision becomes Other and the caller passes the transport
    // stream on unchanged. Ported from QOCAST (webplayer/av1_ts.py), which was ported from DH1RK's Open Tuner
    // (Transport/Av1TsToMatroska.cs, GPL-3.0), R01.01.
    internal sealed class Av1TsToMatroska
    {
        public enum Kind { Undecided, Av1, Other }

        private const int TS = 188;
        private const long PtsRange = 1L << 33;
        private const double DecideSeconds = 4, AudioWaitSeconds = 3;
        private static readonly int[] AacRates = { 96000, 88200, 64000, 48000, 44100, 32000, 24000, 22050, 16000, 12000, 11025, 8000, 7350 };
        private static readonly byte[] Unknown = { 0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF };
        // MPEG-1/2/4, H.264, H.265, H.266: not AV1, no conversion
        private static readonly int[] KnownVideo = { 0x01, 0x02, 0x10, 0x1B, 0x24, 0x33 };

        private sealed class Pes { public readonly List<byte> Data = new List<byte>(); public bool Active; public int Length; }

        public Kind Decision { get; private set; }

        private byte[] _pending = new byte[0];
        private int _pmtPid = -1, _candidate = -1, _videoPid = -1, _audioPid = -1;
        private readonly Pes _video = new Pes(), _audio = new Pes();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private bool _headerWritten, _waitingForKey = true, _audioInHeader;
        private byte[] _sequence;
        private int[] _format;                       // profile, level, tier, width, height
        private int _audioRate, _audioChannels;
        private byte[] _audioConfig;
        private byte[] _pendingUnit;                 // a key unit waiting for the audio format
        private long _pendingPts;
        private double _keySeenAt = -1;
        private readonly long?[] _last = new long?[3];
        private readonly long[] _unwrapped = new long[3];
        private long _base;
        private long _clusterMs = -1;
        private List<byte[]> _out = new List<byte[]>();

        // ---- transport stream

        // Matroska chunks; empty until decided, and always for a stream that is not AV1.
        public List<byte[]> Push(byte[] block, int count)
        {
            if (Decision == Kind.Other) return new List<byte[]>();
            if (Decision == Kind.Undecided && _clock.Elapsed.TotalSeconds > DecideSeconds)
            {
                Decision = Kind.Other;
                return new List<byte[]>();
            }
            var data = new byte[_pending.Length + count];
            Buffer.BlockCopy(_pending, 0, data, 0, _pending.Length);
            Buffer.BlockCopy(block, 0, data, _pending.Length, count);
            int start = 0;
            while (start + TS <= data.Length)
            {
                if (data[start] != 0x47 || (start + 2 * TS <= data.Length && data[start + TS] != 0x47)) { start++; continue; }
                Packet(data, start);
                start += TS;
                if (Decision == Kind.Other) { _pending = new byte[0]; return new List<byte[]>(); }
            }
            _pending = Slice(data, start, data.Length - start);
            var result = _out;
            _out = new List<byte[]>();
            return result;
        }

        private void Packet(byte[] d, int o)
        {
            if ((d[o + 1] & 0x80) != 0) return;
            int pid = (d[o + 1] & 0x1F) << 8 | d[o + 2];
            bool pusi = (d[o + 1] & 0x40) != 0;
            int control = d[o + 3] >> 4 & 3;
            int start = o + 4 + ((control & 2) != 0 ? 1 + d[o + 4] : 0);
            if ((control & 1) == 0 || start >= o + TS) return;
            byte[] payload = Slice(d, start, o + TS - start);
            if (pid == 0)
            {
                if (_pmtPid < 0) ReadPat(payload, pusi);
                return;
            }
            if (Decision == Kind.Undecided)
            {
                if (pid == _pmtPid) ReadPmt(payload, pusi);
                else if (pid == _candidate && pusi) CheckCandidate(payload);
                return;
            }
            if (Decision != Kind.Av1) return;
            if (pid == _videoPid) HandlePes(_video, payload, pusi, true);
            else if (pid == _audioPid) HandlePes(_audio, payload, pusi, false);
        }

        private void ReadPat(byte[] payload, bool pusi)
        {
            if (!pusi || payload.Length == 0) return;
            if (1 + payload[0] > payload.Length) return;
            byte[] s = Slice(payload, 1 + payload[0], payload.Length - 1 - payload[0]);
            if (s.Length < 12 || s[0] != 0) return;
            int end = Math.Min(3 + ((s[1] & 0x0F) << 8 | s[2]) - 4, s.Length);
            for (int i = 8; i < end - 3; i += 4)
                if ((s[i] << 8 | s[i + 1]) != 0) { _pmtPid = (s[i + 2] & 0x1F) << 8 | s[i + 3]; return; }
        }

        private void ReadPmt(byte[] payload, bool pusi)
        {
            if (!pusi || payload.Length == 0) return;
            if (1 + payload[0] > payload.Length) return;
            byte[] s = Slice(payload, 1 + payload[0], payload.Length - 1 - payload[0]);
            if (s.Length < 12 || s[0] != 2) return;
            int end = 3 + ((s[1] & 0x0F) << 8 | s[2]) - 4;
            if (end > s.Length) return;                          // a PMT longer than one packet: wait, or time out
            int i = 12 + ((s[10] & 0x0F) << 8 | s[11]);
            int video = -1, audio = -1, candidate = -1;
            bool knownVideo = false;
            while (i + 5 <= end)
            {
                int kind = s[i];
                int pid = (s[i + 1] & 0x1F) << 8 | s[i + 2];
                int info = (s[i + 3] & 0x0F) << 8 | s[i + 4];
                int d = i + 5, dEnd = Math.Min(i + 5 + info, end);
                bool labelled = false;
                while (d + 2 <= dEnd)
                {
                    int tag = s[d], length = s[d + 1];
                    if (tag == 0x05 && length >= 4 && d + 6 <= s.Length && s[d + 2] == 'A' && s[d + 3] == 'V' && s[d + 4] == '0' && s[d + 5] == '1')
                        labelled = true;
                    d += 2 + length;
                }
                if (Array.IndexOf(KnownVideo, kind) >= 0) knownVideo = true;
                else if (kind == 0x06 && labelled && video < 0) video = pid;
                else if (kind == 0x06 && info == 0 && candidate < 0) candidate = pid;
                else if (kind == 0x0F && audio < 0) audio = pid;
                i += 5 + info;
            }
            if (knownVideo) Decision = Kind.Other;
            else if (video >= 0) { _videoPid = video; _audioPid = audio; Decision = Kind.Av1; }
            else if (candidate >= 0) { _candidate = candidate; _audioPid = audio; }
            else Decision = Kind.Other;
        }

        // A private stream without label: AV1 if it starts with a temporal delimiter and a plausible OBU.
        private void CheckCandidate(byte[] p)
        {
            if (p.Length < 16 || p[0] != 0 || p[1] != 0 || p[2] != 1) return;
            int s = 9 + p[8];
            if (s + 3 > p.Length) return;
            bool av1 = false;
            if (p[s] == 0x12 && p[s + 1] == 0x00)
            {
                int header = p[s + 2];
                int kind = header >> 3 & 0x0F;
                av1 = (header & 0x80) == 0 && (header & 0x02) != 0 && (kind == 1 || kind == 3 || kind == 6 || kind == 7);
            }
            if (av1) { _videoPid = _candidate; Decision = Kind.Av1; }
            else Decision = Kind.Other;
        }

        // ---- PES

        private void HandlePes(Pes pes, byte[] payload, bool pusi, bool isVideo)
        {
            if (pusi)
            {
                Flush(pes, isVideo);
                pes.Data.Clear();
                pes.Active = false;
                if (payload.Length < 9 || payload[0] != 0 || payload[1] != 0 || payload[2] != 1) return;
                int length = payload[4] << 8 | payload[5];
                pes.Length = length != 0 ? length + 6 : 0;
                pes.Active = true;
            }
            else if (!pes.Active) return;
            pes.Data.AddRange(payload);
            if (pes.Length != 0 && pes.Data.Count >= pes.Length)
            {
                Flush(pes, isVideo);
                pes.Data.Clear();
                pes.Active = false;
            }
        }

        private void Flush(Pes pes, bool isVideo)
        {
            if (!pes.Active || pes.Data.Count < 9) return;
            byte[] data = pes.Data.ToArray();
            if (pes.Length != 0 && data.Length > pes.Length) data = Slice(data, 0, pes.Length);
            int flags = data[7], header = data[8];
            int first = 9 + header;
            if (first > data.Length || (flags & 0x80) == 0 || header < 5) return;
            long pts = (long)(data[9] & 0x0E) << 29 | (long)data[10] << 22 | (long)(data[11] & 0xFE) << 14 | (long)data[12] << 7 | (long)(data[13] >> 1);
            try
            {
                if (isVideo) VideoUnit(data, first, pts);
                else AudioPes(data, first, pts);
            }
            catch (FormatException) { }                          // a damaged unit is dropped
            catch (IndexOutOfRangeException) { }
            catch (ArgumentException) { }
        }

        private long Unwrap(int track, long pts)
        {
            long? last = _last[track];
            if (!last.HasValue) _unwrapped[track] = pts;
            else
            {
                long delta = pts - last.Value;
                if (delta < -PtsRange / 2) delta += PtsRange;
                else if (delta > PtsRange / 2) delta -= PtsRange;
                _unwrapped[track] += delta;
            }
            _last[track] = pts;
            return _unwrapped[track];
        }

        // ---- video

        private void VideoUnit(byte[] d, int start, long pts)
        {
            long time = Unwrap(1, pts);
            var unit = new List<byte>();
            byte[] sequence = null;
            int p = start;
            while (p < d.Length)
            {
                int obuStart = p;
                int header = d[p++];
                if ((header & 0x80) != 0) throw new FormatException("no OBU");
                int kind = header >> 3 & 0x0F;
                if ((header & 0x04) != 0) p++;
                if ((header & 0x02) == 0) throw new FormatException("OBU without size field");
                long size = 0;
                for (int i = 0; i < 8; i++)
                {
                    int b = d[p++];
                    size |= (long)(b & 0x7F) << (7 * i);
                    if ((b & 0x80) == 0) break;
                }
                long obuEnd = p + size;
                if (obuEnd > d.Length) throw new FormatException("OBU too long");
                if (kind != 2)                                   // the temporal delimiter is not in Matroska
                {
                    for (int i = obuStart; i < obuEnd; i++) unit.Add(d[i]);
                    if (kind == 1) sequence = Slice(d, obuStart, (int)obuEnd - obuStart);
                }
                p = (int)obuEnd;
            }
            if (unit.Count == 0) return;
            bool key = sequence != null;
            byte[] unitBytes = unit.ToArray();
            if (!_headerWritten)
            {
                if (!key) return;                                // the start is in the middle of a GOP
                int[] format = SequenceHeader(sequence);
                if (format == null) return;
                _sequence = sequence;
                _format = format;
                _pendingUnit = unitBytes;
                _pendingPts = time;
                if (_keySeenAt < 0) _keySeenAt = _clock.Elapsed.TotalSeconds;
                // the audio format comes from the first ADTS frame; without audio for 3 s the picture starts alone
                if (_audioConfig != null || _audioPid < 0 || _clock.Elapsed.TotalSeconds - _keySeenAt > AudioWaitSeconds)
                    StartOutput();
                return;
            }
            if (_waitingForKey && !key) return;
            _waitingForKey = false;
            Block(1, time, key, unitBytes, key);
        }

        // ---- audio

        private void AudioPes(byte[] d, int start, long pts)
        {
            long time = Unwrap(2, pts);
            int p = start, index = 0;
            while (p + 7 <= d.Length)
            {
                if (d[p] != 0xFF || (d[p + 1] & 0xF0) != 0xF0) { p++; continue; }
                int header = (d[p + 1] & 1) != 0 ? 7 : 9;
                int profile = d[p + 2] >> 6 & 3;
                int rateIndex = d[p + 2] >> 2 & 0x0F;
                int channels = (d[p + 2] & 1) << 2 | d[p + 3] >> 6;
                int length = (d[p + 3] & 3) << 11 | d[p + 4] << 3 | d[p + 5] >> 5;
                if (length < header || p + length > d.Length || rateIndex >= AacRates.Length) break;
                if (_audioConfig == null)
                {
                    int config = (profile + 1) << 11 | rateIndex << 7 | channels << 3;
                    _audioRate = AacRates[rateIndex];
                    _audioChannels = channels != 0 ? channels : 2;
                    _audioConfig = new[] { (byte)(config >> 8), (byte)config };
                    if (!_headerWritten && _pendingUnit != null) StartOutput();
                }
                if (_headerWritten && _audioInHeader && !_waitingForKey)
                {
                    long frame = time + index * 1024L * 90000 / Math.Max(1, _audioRate);
                    if (frame >= _base) Block(2, frame, true, Slice(d, p + header, length - header), false);
                }
                index++;
                p += length;
            }
        }

        // ---- Matroska

        private void StartOutput()
        {
            byte[] unit = _pendingUnit;
            long pts = _pendingPts;
            _pendingUnit = null;
            _base = pts;
            _out.Add(MatroskaHeader());
            _headerWritten = true;
            _waitingForKey = false;
            Block(1, pts, true, unit, true);
        }

        private void Block(int track, long pts90k, bool key, byte[] payload, bool newCluster)
        {
            long ms = Math.Max(0, (pts90k - _base) / 90);
            long rel = ms - (_clusterMs >= 0 ? _clusterMs : 0);
            var chunk = new List<byte>();
            if (_clusterMs < 0 || (track == 1 && newCluster) || Math.Abs(rel) > 30000)
            {
                _clusterMs = ms;
                rel = 0;
                chunk.AddRange(Id(0x1F43B675));
                chunk.AddRange(Unknown);
                chunk.AddRange(UInt(0xE7, (ulong)ms));
            }
            chunk.AddRange(Id(0xA3));
            chunk.AddRange(Size(4 + payload.Length));
            chunk.Add((byte)(0x80 | track));
            chunk.Add((byte)(rel >> 8 & 0xFF));
            chunk.Add((byte)(rel & 0xFF));
            chunk.Add((byte)(key ? 0x80 : 0));
            chunk.AddRange(payload);
            _out.Add(chunk.ToArray());
        }

        private byte[] MatroskaHeader()
        {
            var o = new List<byte>();
            var ebml = Cat(UInt(0x4286, 1), UInt(0x42F7, 1), UInt(0x42F2, 4), UInt(0x42F3, 8),
                Text(0x4282, "matroska"), UInt(0x4287, 4), UInt(0x4285, 2));
            o.AddRange(Element(0x1A45DFA3, ebml));
            o.AddRange(Id(0x18538067));
            o.AddRange(Unknown);
            o.AddRange(Element(0x1549A966, Cat(UInt(0x2AD7B1, 1000000), Text(0x4D80, "HB9 MultiTiouner"), Text(0x5741, "HB9 MultiTiouner"))));
            int profile = _format[0], level = _format[1], tier = _format[2], width = _format[3], height = _format[4];
            var av1c = new List<byte> { 0x81, (byte)(profile << 5 | level & 0x1F), (byte)(tier << 7 | 0x0C), 0 };
            av1c.AddRange(_sequence);
            var video = Cat(UInt(0xD7, 1), UInt(0x73C5, 1), UInt(0x83, 1), UInt(0x9C, 0), Text(0x86, "V_AV1"),
                Element(0x63A2, av1c.ToArray()), Element(0xE0, Cat(UInt(0xB0, (ulong)width), UInt(0xBA, (ulong)height))));
            var tracks = new List<byte>(Element(0xAE, video));
            _audioInHeader = _audioConfig != null;
            if (_audioConfig != null)
            {
                byte[] rate = BitConverter.GetBytes((double)_audioRate);
                Array.Reverse(rate);                             // big endian
                var audio = Cat(UInt(0xD7, 2), UInt(0x73C5, 2), UInt(0x83, 2), UInt(0x9C, 0), Text(0x86, "A_AAC"),
                    Element(0x63A2, _audioConfig),
                    Element(0xE1, Cat(Element(0xB5, rate), UInt(0x9F, (ulong)_audioChannels))));
                tracks.AddRange(Element(0xAE, audio));
            }
            o.AddRange(Element(0x1654AE6B, tracks.ToArray()));
            return o.ToArray();
        }

        // ---- EBML writing

        private static byte[] Id(ulong value)
        {
            int length = 1;
            while (length < 8 && (value >> (8 * length)) != 0) length++;
            var b = new byte[length];
            for (int i = 0; i < length; i++) b[i] = (byte)(value >> (8 * (length - 1 - i)));
            return b;
        }

        private static byte[] Size(long size)
        {
            int length = 1;
            while (length < 8 && size >= (1L << (7 * length)) - 1) length++;
            long value = size | (1L << (7 * length));
            var b = new byte[length];
            for (int i = 0; i < length; i++) b[i] = (byte)(value >> (8 * (length - 1 - i)));
            return b;
        }

        private static byte[] Element(ulong id, byte[] payload) { return Cat(Id(id), Size(payload.Length), payload); }
        private static byte[] UInt(ulong id, ulong value) { return Element(id, Id(value)); }   // Id() = minimal big-endian bytes (a zero is one byte)
        private static byte[] Text(ulong id, string value) { return Element(id, System.Text.Encoding.ASCII.GetBytes(value)); }

        private static byte[] Cat(params byte[][] parts)
        {
            int total = 0;
            foreach (var p in parts) total += p.Length;
            var r = new byte[total];
            int at = 0;
            foreach (var p in parts) { Buffer.BlockCopy(p, 0, r, at, p.Length); at += p.Length; }
            return r;
        }

        private static byte[] Slice(byte[] d, int start, int length)
        {
            var r = new byte[length];
            Buffer.BlockCopy(d, start, r, 0, length);
            return r;
        }

        // ---- the AV1 sequence header

        private sealed class Bits
        {
            private readonly byte[] _data;
            private int _at;
            public bool Overrun;
            public Bits(byte[] data, int start) { _data = data; _at = start * 8; }
            public long U(int count)
            {
                long value = 0;
                for (int i = 0; i < count; i++)
                {
                    int b = _at >> 3;
                    if (b >= _data.Length) { Overrun = true; return 0; }
                    value = value << 1 | (long)(_data[b] >> (7 - (_at & 7)) & 1);
                    _at++;
                }
                return value;
            }
        }

        // profile, level, tier, width, height from a sequence header OBU (with its header and size field), or null.
        private static int[] SequenceHeader(byte[] obu)
        {
            int pos = 1 + ((obu[0] & 0x04) != 0 ? 1 : 0);
            while (pos < obu.Length && (obu[pos] & 0x80) != 0) pos++;
            pos++;                                               // the leb128 size field
            var r = new Bits(obu, pos);
            int profile = (int)r.U(3);
            r.U(1);                                              // still picture
            long reduced = r.U(1);
            int level = 0, tier = 0, delayBits = 0;
            if (reduced != 0) level = (int)r.U(5);
            else
            {
                long decoderModel = 0;
                if (r.U(1) != 0)                                 // timing info
                {
                    r.U(32); r.U(32);
                    if (r.U(1) != 0)                             // equal picture interval: uvlc
                    {
                        int zeros = 0;
                        while (zeros < 32 && r.U(1) == 0 && !r.Overrun) zeros++;
                        if (zeros < 32) r.U(zeros);
                    }
                    decoderModel = r.U(1);
                    if (decoderModel != 0) { delayBits = (int)r.U(5) + 1; r.U(32); r.U(5); r.U(5); }
                }
                long displayDelay = r.U(1);
                long points = r.U(5) + 1;
                for (int index = 0; index < points; index++)     // operating points
                {
                    r.U(12);
                    int pointLevel = (int)r.U(5);
                    int pointTier = pointLevel > 7 ? (int)r.U(1) : 0;
                    if (index == 0) { level = pointLevel; tier = pointTier; }
                    if (decoderModel != 0 && r.U(1) != 0) { r.U(delayBits); r.U(delayBits); r.U(1); }
                    if (displayDelay != 0 && r.U(1) != 0) r.U(4);
                }
            }
            int widthBits = (int)r.U(4) + 1, heightBits = (int)r.U(4) + 1;
            long width = r.U(widthBits) + 1, height = r.U(heightBits) + 1;
            if (r.Overrun || width <= 1 || height <= 1) return null;
            return new[] { profile, level, tier, (int)width, (int)height };
        }
    }
}
