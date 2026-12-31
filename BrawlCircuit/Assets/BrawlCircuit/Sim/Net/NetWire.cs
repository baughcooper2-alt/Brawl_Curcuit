// =============================================================================
// NetWire.cs - the bytes of the online game's packets. NetClient (the game's side) and GameServer (the server's) write and
// read them, UdpLink carries them. Every packet: 'B' 'C', the protocol version, its type, then its fields, little-endian.
//   HELLO / WELCOME    who this is; the session number every later packet carries, and their ranks
//   ASK / STATE        the game: its picks and what it wants next (one numbered request, until the server has done it);
//                      the server: the room, the search or the open rooms, over and over
//   INPUT / FRAME      a match: what this player pressed; what everybody pressed, who has gone, who is ahead
//   FIND / FOUND       which servers there are on this network
//   BYE                gone
// A packet lost costs nothing: everything is sent again until the other side says it has it.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace BrawlCircuit.Sim
{
    public static class NetMsg
    {
        public const byte Version = 7; // (a game whose packets differ: bump it)
        public const byte Hello = 1, Welcome = 2, Ask = 3, State = 4, Input = 5, Frame = 6, Find = 7, Found = 8, Bye = 9;

        public static NetWriter Begin(byte type)
        {
            var w = new NetWriter();
            w.U8((byte)'B');
            w.U8((byte)'C');
            w.U8(Version);
            w.U8(type);
            return w;
        }

        // A packet of ours (right header and version): its type and a reader at its fields.
        public static bool Open(byte[] data, int length, out byte type, out NetReader r)
        {
            type = 0;
            r = new NetReader(data, length, 4);
            if (data == null || length < 4 || data[0] != 'B' || data[1] != 'C' || data[2] != Version) return false;
            type = data[3];
            return true;
        }

        public static bool IsOurs(byte[] data, int length) => data != null && length >= 4 && data[0] == 'B' && data[1] == 'C';
    }

    public sealed class NetWriter
    {
        byte[] buf = new byte[256];
        int n;

        void Room(int k)
        {
            if (n + k <= buf.Length) return;
            Array.Resize(ref buf, Math.Max(buf.Length * 2, n + k));
        }

        public void U8(int v) { Room(1); buf[n++] = (byte)v; }
        public void Bool(bool v) => U8(v ? 1 : 0);
        public void U16(int v) { Room(2); buf[n++] = (byte)v; buf[n++] = (byte)(v >> 8); }
        public void I32(int v) { Room(4); for (int i = 0; i < 4; i++) buf[n++] = (byte)(v >> (8 * i)); }
        public void U32(uint v) => I32((int)v);
        public void U64(ulong v) { Room(8); for (int i = 0; i < 8; i++) buf[n++] = (byte)(v >> (8 * i)); }
        public void F64(double v) => U64((ulong)BitConverter.DoubleToInt64Bits(v));
        public void Str(string s)
        {
            var b = Encoding.UTF8.GetBytes(s ?? "");
            int len = Math.Min(b.Length, 255);
            U8(len);
            Room(len);
            Array.Copy(b, 0, buf, n, len);
            n += len;
        }

        public int Length => n;
        public byte[] ToArray()
        {
            var a = new byte[n];
            Array.Copy(buf, a, n);
            return a;
        }
    }

    // Reads a packet's fields; reading past its end gives zeros and sets ok false (a short or broken packet is dropped).
    public struct NetReader
    {
        readonly byte[] b;
        readonly int len;
        int i;
        public bool ok;

        public NetReader(byte[] data, int length, int at)
        {
            b = data;
            len = data == null ? 0 : Math.Min(length, data.Length);
            i = at;
            ok = true;
        }

        bool Has(int k)
        {
            if (i + k <= len) return true;
            ok = false;
            i = len;
            return false;
        }

        public int U8() => Has(1) ? b[i++] : 0;
        public bool Bool() => U8() != 0;
        public int U16()
        {
            if (!Has(2)) return 0;
            int v = b[i] | (b[i + 1] << 8);
            i += 2;
            return v;
        }
        public int I32()
        {
            if (!Has(4)) return 0;
            int v = b[i] | (b[i + 1] << 8) | (b[i + 2] << 16) | (b[i + 3] << 24);
            i += 4;
            return v;
        }
        public uint U32() => (uint)I32();
        public ulong U64()
        {
            if (!Has(8)) return 0;
            ulong v = 0;
            for (int k = 0; k < 8; k++) v |= (ulong)b[i + k] << (8 * k);
            i += 8;
            return v;
        }
        public double F64() => BitConverter.Int64BitsToDouble((long)U64());
        public string Str()
        {
            int l = U8();
            if (!Has(l)) return "";
            var s = Encoding.UTF8.GetString(b, i, l);
            i += l;
            return s;
        }
    }

    // A player's inputs on the wire: each stick axis in hundredths (InputFrame.Quantize's own steps) and the buttons.
    public static class NetInput
    {
        public static void Write(NetWriter w, InputFrame f)
        {
            w.U8((byte)(sbyte)Hundredths(f.lx));
            w.U8((byte)(sbyte)Hundredths(f.ly));
            w.U8((byte)(sbyte)Hundredths(f.cx));
            w.U8((byte)(sbyte)Hundredths(f.cy));
            w.U16(f.buttons);
        }

        public static InputFrame Read(ref NetReader r)
        {
            double lx = (sbyte)r.U8(), ly = (sbyte)r.U8(), cx = (sbyte)r.U8(), cy = (sbyte)r.U8();
            return new InputFrame { lx = lx / 100, ly = ly / 100, cx = cx / 100, cy = cy / 100, buttons = r.U16() };
        }

        // What the other machine will read for this frame (the local sim plays the very same).
        public static InputFrame RoundTrip(InputFrame f)
        {
            var w = new NetWriter();
            Write(w, f);
            var r = new NetReader(w.ToArray(), w.Length, 0);
            return Read(ref r);
        }

        static int Hundredths(double v)
        {
            if (v > 1) v = 1;
            if (v < -1) v = -1;
            return (int)SimMath.JsRound(v * 100);
        }
    }

    // What a player brings: their fighter (or three, in squads) and its look, and how they play.
    public sealed class NetPick
    {
        public string fighters = "";    // "darwin", or "darwin,echo,briggs"
        public string skins = "";       // "0", or "0,2,1": SkinTable's numbers
        public string kos = "";         // "own", or "own,fire,ice": their KO effects (KoStyles)
        public bool tapJump, cStickTilt, ready;
        public string stage = "";       // the one in charge's: "random", or "<id>", "<id>:<layout>"
        public string rules = "";       // ...and a line about their rules, for the others to read

        public void Write(NetWriter w)
        {
            w.Str(fighters);
            w.Str(skins);
            w.Str(kos);
            w.Bool(tapJump);
            w.Bool(cStickTilt);
            w.Bool(ready);
            w.Str(stage);
            w.Str(rules);
        }

        public static NetPick Read(ref NetReader r) => new NetPick
        {
            fighters = Net.Plain(r.Str(), 64), skins = Net.Plain(r.Str(), 24), kos = Net.Plain(r.Str(), 48), tapJump = r.Bool(), cStickTilt = r.Bool(), ready = r.Bool(),
            stage = Net.Plain(r.Str(), 40), rules = Net.Plain(r.Str(), 60),
        };
    }

    // The kinds of match, in the order the menu has them.
    public enum NetMode { Solo, Teams, Squads, TeamSquads }

    public static class Net
    {
        public const int SquadSize = 3;
        public static int Players(NetMode m) => m == NetMode.Teams || m == NetMode.TeamSquads ? 4 : 2;
        public static bool Teams(NetMode m) => m == NetMode.Teams || m == NetMode.TeamSquads;
        public static bool Squads(NetMode m) => m == NetMode.Squads || m == NetMode.TeamSquads;

        // Text from another machine, made safe to show: letters, digits and a few signs, no longer than `max`.
        public static string Plain(string s, int max)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "")
            {
                if (sb.Length >= max) break;
                if (c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || " _-.,:%'".IndexOf(c) >= 0) sb.Append(c);
            }
            return sb.ToString();
        }

        public static string Name(string s)
        {
            string n = Plain(s, 12).Trim().ToUpperInvariant();
            return n.Length > 0 ? n : "PLAYER";
        }

        // The ladder: a rating is a number round 1000, and these are its rungs.
        public static readonly string[] Ranks = { "SPARK", "COPPER", "SILVER", "GOLD", "VOLT", "GRAND CIRCUIT" };
        static readonly int[] From = { 0, 950, 1050, 1150, 1300, 1450 };
        public static int Rank(int rating)
        {
            int r = 0;
            while (r + 1 < From.Length && rating >= From[r + 1]) r++;
            return r;
        }
        // How far up its rung a rating is, 0..1.
        public static double Rung(int rating)
        {
            int r = Rank(rating);
            if (r == From.Length - 1) return 1;
            int lo = r == 0 ? 800 : From[r];
            return Math.Max(0, Math.Min(1, (rating - lo) / (double)(From[r + 1] - lo)));
        }

        // A season is a quarter of a year; the first is January to March 2027.
        public static int Season(DateTime utc) => (utc.Year - 2027) * 4 + (utc.Month - 1) / 3 + 1;
        public static DateTime SeasonEnds(int season) => new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(season * 3);
        public static string SeasonName(int season) => season <= 0 ? "PRESEASON" : "SEASON " + season;
    }

    // A match as it was started: everything every machine needs to build the same world.
    public sealed class NetSetup
    {
        public int match;    // its number in this room (1, 2...): old packets are told apart by it
        public int delay;    // ticks between pressing and playing (Rollback)
        public uint seed;
        public string stageId = "", layout = "";
        public bool battlefield, platforms, flat, hazards;
        public int stocks = 3, timeLimit, items;
        public bool timeBattle, surge, supers;
        public double surgeRate = 1, launchRate = 1;
        public int movement; // the GAME RULES' MOVEMENT preset (MovementFeel)
        public readonly List<Player> players = new List<Player>();

        public sealed class Player
        {
            public string name = "", charId = "", squad = "", skins = "", kos = "";
            public int team = -1;
            public bool tapJump, cStickTilt;
        }

        public void Write(NetWriter w)
        {
            w.U16(match);
            w.U8(delay);
            w.U32(seed);
            w.Str(stageId);
            w.Bool(battlefield);
            w.Bool(platforms);
            w.Bool(flat);
            w.Str(layout);
            w.Bool(hazards);
            w.U8(items);
            w.U8(stocks);
            w.Bool(timeBattle);
            w.I32(timeLimit);
            w.Bool(surge);
            w.F64(surgeRate);
            w.F64(launchRate);
            w.U8(movement);
            w.Bool(supers);
            w.U8(players.Count);
            foreach (var p in players)
            {
                w.Str(p.name);
                w.Str(p.charId);
                w.Str(p.squad);
                w.Str(p.skins);
                w.Str(p.kos);
                w.U8(p.team + 1);
                w.Bool(p.tapJump);
                w.Bool(p.cStickTilt);
            }
        }

        public static NetSetup Read(ref NetReader r)
        {
            var s = new NetSetup
            {
                match = r.U16(), delay = r.U8(), seed = r.U32(), stageId = r.Str(), battlefield = r.Bool(), platforms = r.Bool(), flat = r.Bool(), layout = r.Str(), hazards = r.Bool(), items = r.U8(),
                stocks = r.U8(), timeBattle = r.Bool(), timeLimit = r.I32(), surge = r.Bool(), surgeRate = r.F64(), launchRate = r.F64(),
                movement = r.U8(), supers = r.Bool(),
            };
            int n = Math.Min(r.U8(), 8);
            for (int i = 0; i < n; i++)
                s.players.Add(new Player { name = Net.Name(r.Str()), charId = r.Str(), squad = r.Str(), skins = Net.Plain(r.Str(), 24), kos = Net.Plain(r.Str(), 48), team = r.U8() - 1, tapJump = r.Bool(), cStickTilt = r.Bool() });
            return s;
        }

        // Can this machine play it: does it have every fighter and the stage, are the numbers sane? (It comes from someone else's.)
        public bool Playable()
        {
            if (players.Count < 2 || players.Count > 4 || !GameData.Stages.ContainsKey(stageId)) return false;
            if (stocks < 1 || stocks > 99 || timeLimit < 0 || timeLimit > 3600 || delay > 8 || !(surgeRate > 0 && surgeRate <= 10) || !(launchRate > 0 && launchRate <= 10)) return false;
            foreach (var p in players)
            {
                if (!GameData.Characters.ContainsKey(p.charId) || p.team > 3) return false;
                if (p.squad.Length == 0) continue;
                var ids = p.squad.Split(',');
                if (ids.Length > 5 || ids[0] != p.charId) return false;
                foreach (var id in ids) if (!GameData.Characters.TryGetValue(id, out var d) || d.duo != null) return false;
            }
            return true;
        }

        // The world every machine builds.
        public WorldConfig ToConfig()
        {
            var cfg = new WorldConfig
            {
                stageId = stageId, seed = seed, stocks = stocks, platforms = platforms, battlefield = battlefield, flat = flat, layout = layout, hazards = hazards, items = items,
                timeBattle = timeBattle, timeLimit = timeLimit, surge = surge, surgeRate = surgeRate, launchRate = launchRate,
                movement = movement, supers = supers,
            };
            foreach (var p in players) cfg.players.Add(new PlayerConfig { charId = p.charId, squad = p.squad.Length > 0 ? p.squad : null, ko = p.kos, team = p.team, tapJump = p.tapJump, cStickTilt = p.cStickTilt });
            return cfg;
        }
    }
}
