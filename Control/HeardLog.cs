using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace QocastPlayer.Control
{
    internal sealed class HeardLog
    {
        internal sealed class Entry
        {
            public string callsign, name, info, mode, radio;
            public DateTime startUtc, lastUtc;
            public int looks, overSeconds, overRun, strengthCount;
            public double strengthSum, maxDbb, merSum, mhz;
            public uint srKs;
            public double? avgDbb { get { return strengthCount == 0 ? (double?)null : strengthSum / strengthCount; } }
            public double? strongestDbb { get { return strengthCount == 0 ? (double?)null : maxDbb; } }
            public double avgMer { get { return looks == 0 ? 0 : merSum / looks; } }
            public double seconds { get { return (lastUtc - startUtc).TotalSeconds + 1; } }
        }
        internal sealed class Period { public DateTime startUtc, endUtc; }
        internal sealed class Store { public List<Entry> entries = new List<Entry>(); public List<Period> listening = new List<Period>(); }
        private readonly string _path;
        private readonly Dictionary<string, Entry> _active = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private readonly Store _store;
        private Period _period;
        private DateTime _lastSave;
        public HeardLog(string path)
        {
            _path = path;
            try { _store = File.Exists(path) ? JsonConvert.DeserializeObject<Store>(File.ReadAllText(path)) ?? new Store() : new Store(); }
            catch (Exception ex) { Serilog.Log.Warning(ex, "Could not load stations heard history"); _store = new Store(); }
            if (_store.entries == null) _store.entries = new List<Entry>();
            if (_store.listening == null) _store.listening = new List<Period>();
        }
        public void Tick(DateTime now, IEnumerable<Entry> samples, bool listening)
        {
            if (listening)
            {
                if (_period == null || (now - _period.endUtc).TotalSeconds > 60) { _period = new Period { startUtc = now }; _store.listening.Add(_period); }
                _period.endUtc = now;
            }
            else _period = null;
            foreach (Entry sample in samples)
            {
                string key = !String.IsNullOrEmpty(sample.callsign) ? sample.callsign : sample.name;
                if (String.IsNullOrWhiteSpace(key)) continue;
                Entry e;
                if (!_active.TryGetValue(key, out e)) _active[key] = e = new Entry { startUtc = now, lastUtc = now.AddSeconds(-1) };
                if (now <= e.lastUtc) continue;
                e.lastUtc = now; e.looks++; e.callsign = sample.callsign; e.name = sample.name; e.info = sample.info; e.radio = sample.radio; e.mhz = sample.mhz; e.srKs = sample.srKs; e.mode = sample.mode; e.merSum += sample.merSum;
                if (sample.strengthCount > 0) { double db = sample.strengthSum; e.maxDbb = e.strengthCount == 0 ? db : Math.Max(e.maxDbb, db); e.strengthSum += db; e.strengthCount++; e.overRun = db >= .2 ? e.overRun + 1 : 0; if (e.overRun == 3) e.overSeconds += 3; else if (e.overRun > 3) e.overSeconds++; }
                else e.overRun = 0;
            }
            foreach (string key in _active.Where(pair => (now - pair.Value.lastUtc).TotalSeconds >= 180).Select(pair => pair.Key).ToArray())
            { Entry entry = _active[key]; if (entry.looks >= 20) _store.entries.Add(entry); _active.Remove(key); }
            if ((now - _lastSave).TotalSeconds >= 60) { Save(); _lastSave = now; }
        }
        public object Snapshot() { return new { entries = _store.entries.Concat(_active.Values.Where(e => e.looks >= 20)).ToArray(), listening = _store.listening.ToArray(), active = _active.Values.Where(e => e.looks >= 20).Select(e => e.startUtc).ToArray() }; }
        public void Close() { foreach (Entry e in _active.Values.Where(e => e.looks >= 20)) _store.entries.Add(e); _active.Clear(); Save(); }
        private void Save()
        {
            try { string temp = _path + ".tmp"; File.WriteAllText(temp, JsonConvert.SerializeObject(_store)); if (File.Exists(_path)) File.Replace(temp, _path, null); else File.Move(temp, _path); }
            catch (Exception ex) { Serilog.Log.Warning(ex, "Could not save stations heard history"); }
        }
    }
}
