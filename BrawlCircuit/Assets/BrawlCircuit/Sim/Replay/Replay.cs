// =============================================================================
// Replay.cs - a match kept as what it was made from: its rules (WorldConfig), who wore what, and what every player pressed on
// every tick. Played back through the same rules it is the same match, to the last pixel, for a few KB. Only as long as the
// game's own numbers are the same: `data` is their fingerprint (Fingerprint), and a replay from other numbers isn't played.
// File: "BCR1", then gzip of the fields below. No Unity here (GameLoop.Replay.cs plays one, GameUI.Replays.cs lists them).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace BrawlCircuit.Sim
{
    public sealed class Replay
    {
        const string Magic = "BCR1";

        public WorldConfig cfg = new WorldConfig();
        public ulong data;                      // the game data's fingerprint when it was played
        public long when;                       // DateTime ticks, local time
        public bool saved;                      // kept by the player (the others make room for new ones)
        public int winner = -1, winnerTeam = -1;
        public ulong end;                       // WorldHash of the last tick: a playback ends on the same one
        public readonly List<string> tags = new List<string>();       // each player's name ("" none)
        public readonly List<string> controls = new List<string>();   // "cpu", or "" for a person
        public readonly List<int> skins = new List<int>(), levels = new List<int>();
        public readonly List<InputFrame[]> ticks = new List<InputFrame[]>();
        public readonly List<(int tick, int port)> kos = new List<(int, int)>(); // where each knockout is

        public int Players => cfg.players.Count;
        public double Seconds => ticks.Count / (double)Mech.TickRate;

        // One tick as it's played, before the world steps.
        public void Add(InputFrame[] inputs)
        {
            var c = new InputFrame[inputs.Length];
            for (int i = 0; i < c.Length; i++) c[i] = Rounded(inputs[i]);
            ticks.Add(c);
        }

        // ...and after it: the knockouts it had, how it ended.
        public void After(SimWorld w)
        {
            foreach (var e in w.events) if (e.type == "ko" && e.port >= 0) kos.Add((ticks.Count, e.port));
            if (w.phase != "gameover") return;
            winner = w.winner;
            winnerTeam = w.winnerTeam;
        }

        // Exactly what the file can hold. The match itself must be played with these (GameLoop does), so nothing is lost.
        public static InputFrame Rounded(InputFrame f) => new InputFrame { lx = Axis(f.lx) / 100.0, ly = Axis(f.ly) / 100.0, cx = Axis(f.cx) / 100.0, cy = Axis(f.cy) / 100.0, buttons = f.buttons & 0xFFFF };
        static sbyte Axis(double v) => (sbyte)Math.Max(-100, Math.Min(100, Math.Round(v * 100, MidpointRounding.AwayFromZero)));

        // ---------------------------------------------------------------- the file

        public byte[] Bytes()
        {
            var ms = new MemoryStream();
            foreach (char c in Magic) ms.WriteByte((byte)c);
            using (var gz = new GZipStream(ms, CompressionLevel.Optimal, true))
            using (var w = new BinaryWriter(gz))
            {
                w.Write(data);
                w.Write(when);
                w.Write(saved);
                w.Write(winner);
                w.Write(winnerTeam);
                w.Write(end);
                Fields(w, cfg);
                w.Write(Players);
                for (int i = 0; i < Players; i++)
                {
                    Fields(w, cfg.players[i]);
                    w.Write(i < tags.Count ? tags[i] ?? "" : "");
                    w.Write(i < controls.Count ? controls[i] ?? "" : "");
                    w.Write(i < skins.Count ? skins[i] : 0);
                    w.Write(i < levels.Count ? levels[i] : 0);
                }
                w.Write(kos.Count);
                foreach (var (t, p) in kos) { w.Write(t); w.Write(p); }
                w.Write(ticks.Count);
                w.Write(ticks.Count > 0 ? ticks[0].Length : 0);
                // a player's inputs one after another, only where they change: how long they held for, then what
                int seats = ticks.Count > 0 ? ticks[0].Length : 0;
                for (int p = 0; p < seats; p++)
                    for (int t = 0; t < ticks.Count;)
                    {
                        var f = ticks[t][p];
                        int n = 1;
                        while (t + n < ticks.Count && n < 65535 && ticks[t + n][p].Equals(f)) n++;
                        w.Write((ushort)n);
                        w.Write(Axis(f.lx)); w.Write(Axis(f.ly)); w.Write(Axis(f.cx)); w.Write(Axis(f.cy));
                        w.Write((ushort)f.buttons);
                        t += n;
                    }
            }
            return ms.ToArray();
        }

        // Null: not a replay, or a damaged one. head: everything but the inputs (a list of many).
        public static Replay Read(byte[] file, bool head = false)
        {
            try
            {
                for (int i = 0; i < Magic.Length; i++) if (file[i] != Magic[i]) return null;
                using var gz = new GZipStream(new MemoryStream(file, Magic.Length, file.Length - Magic.Length), CompressionMode.Decompress);
                using var r = new BinaryReader(gz);
                var x = new Replay { data = r.ReadUInt64(), when = r.ReadInt64(), saved = r.ReadBoolean(), winner = r.ReadInt32(), winnerTeam = r.ReadInt32(), end = r.ReadUInt64() };
                Fields(r, x.cfg);
                int players = r.ReadInt32();
                if (players < 1 || players > 8) return null;
                for (int i = 0; i < players; i++)
                {
                    var p = new PlayerConfig();
                    Fields(r, p);
                    x.cfg.players.Add(p);
                    x.tags.Add(r.ReadString());
                    x.controls.Add(r.ReadString());
                    x.skins.Add(r.ReadInt32());
                    x.levels.Add(r.ReadInt32());
                }
                for (int n = r.ReadInt32(); n > 0; n--) x.kos.Add((r.ReadInt32(), r.ReadInt32()));
                int count = r.ReadInt32(), seats = r.ReadInt32();
                if (count < 0 || count > 60 * 60 * Mech.TickRate || seats < 0 || seats > 8) return null;
                x.length = count;
                if (head) return x;
                for (int t = 0; t < count; t++) x.ticks.Add(new InputFrame[seats]);
                for (int p = 0; p < seats; p++)
                    for (int t = 0; t < count;)
                    {
                        int n = r.ReadUInt16();
                        if (n == 0 || t + n > count) return null;
                        var f = new InputFrame { lx = r.ReadSByte() / 100.0, ly = r.ReadSByte() / 100.0, cx = r.ReadSByte() / 100.0, cy = r.ReadSByte() / 100.0, buttons = r.ReadUInt16() };
                        while (n-- > 0) x.ticks[t++][p] = f;
                    }
                return x;
            }
            catch (Exception) { return null; } // (cut short, or not one at all)
        }
        int length;
        public int Length => Math.Max(length, ticks.Count);

        // A config's plain fields by name, so one from before a new rule still reads (the new rule at its default).
        static void Fields(BinaryWriter w, object o)
        {
            var all = new List<(string, string)>();
            foreach (var f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var v = f.GetValue(o);
                if (v == null) continue;
                if (v is double d) all.Add((f.Name, d.ToString("R", CultureInfo.InvariantCulture)));
                else if (v is string || v is bool || v is int || v is uint) all.Add((f.Name, Convert.ToString(v, CultureInfo.InvariantCulture)));
            }
            w.Write(all.Count);
            foreach (var (k, v) in all) { w.Write(k); w.Write(v); }
        }

        static void Fields(BinaryReader r, object o)
        {
            for (int n = r.ReadInt32(); n > 0; n--)
            {
                string k = r.ReadString(), v = r.ReadString();
                var f = o.GetType().GetField(k, BindingFlags.Public | BindingFlags.Instance);
                if (f != null) f.SetValue(o, Convert.ChangeType(v, f.FieldType, CultureInfo.InvariantCulture));
            }
        }

        // The fingerprint of the game's numbers: every data file's name and bytes (FNV-1a), in name order.
        public static ulong Fingerprint(string dir)
        {
            ulong h = 14695981039346656037UL;
            void Mix(byte b) { h ^= b; h *= 1099511628211UL; }
            foreach (var part in new[] { "characters", "stages", "." })
            {
                var d = Path.Combine(dir, part);
                if (!Directory.Exists(d)) continue;
                var files = Directory.GetFiles(d, "*.json");
                Array.Sort(files, StringComparer.Ordinal);
                foreach (var f in files)
                {
                    string name = Path.GetFileName(f);
                    if (part == "." && name != "mechanics.json") continue; // (the rest is looks, sounds and menus: they change no match)
                    foreach (char c in name) Mix((byte)c);
                    foreach (byte b in File.ReadAllBytes(f)) if (b != '\r') Mix(b);
                }
            }
            return h;
        }
    }
}
