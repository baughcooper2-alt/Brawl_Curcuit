// =============================================================================
// NetWire.cs - the bytes of an online game's packets (Sim/Net/NetPeer.cs sends them, Runtime/Net/NetLink.cs carries
// them over UDP). Every packet: 'B' 'C', the protocol version, its type, then its fields, little-endian.
//   HELLO / HELLO_ACK   finding each other (Runtime/Net/OnlineSession.cs): the session code, a nonce
//   LOBBY               a player's picks in the lobby (NetPick), sent over and over
//   PING / PONG         the round trip (it sets the input delay)
//   START / START_ACK   the host starts a match (NetSetup), resent until the guest has it
//   INPUT               a player's inputs for the ticks the other may not have yet, their acks, the last state hash
//   LEAVE_MATCH / BYE   out of the match / out of the game
// =============================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace BrawlCircuit.Sim
{
    public static class NetMsg
    {
        public const byte Version = 5; // (a game whose packets differ: bump it, and data/online.json's version with it)
        public const byte Hello = 1, HelloAck = 2, Lobby = 10, Ping = 11, Pong = 12, Start = 20, StartAck = 21, Input = 30,
                          LeaveMatch = 40, Bye = 50;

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

    // One player's picks in the online lobby. The host's also carry the stage and a line about the rules.
    public sealed class NetPick
    {
        public string charId = "sassy"; // or "random": the host rolls one at the start
        public int skin, skin2;
        public bool tapJump, cStickTilt, ready;
        public ulong dataHash;          // the game data's fingerprint (OnlineSession.DataHash): different files, likely out of sync
        public string stage = "";       // host: the stage choice ("random", "<id>", "<id>@bf")
        public bool platforms;          // host: the PLATFORMS switch
        public string rules = "";       // host: e.g. "3 STOCKS" (shown to the guest)

        public void Write(NetWriter w)
        {
            w.Str(charId);
            w.U8(skin);
            w.U8(skin2);
            w.Bool(tapJump);
            w.Bool(cStickTilt);
            w.Bool(ready);
            w.U64(dataHash);
            w.Str(stage);
            w.Bool(platforms);
            w.Str(rules);
        }

        public static NetPick Read(ref NetReader r) => new NetPick
        {
            charId = r.Str(), skin = r.U8(), skin2 = r.U8(), tapJump = r.Bool(), cStickTilt = r.Bool(), ready = r.Bool(),
            dataHash = r.U64(), stage = r.Str(), platforms = r.Bool(), rules = r.Str(),
        };

        public NetPick Copy() => (NetPick)MemberwiseClone();
    }

    // A match as the host started it: everything both machines need to build the same world.
    public sealed class NetSetup
    {
        public int match;    // its number in this session (1, 2...): old packets are told apart by it
        public int delay;    // input delay in ticks (Lockstep)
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
            public string charId;
            public bool tapJump, cStickTilt;
            public int skin, skin2;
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
                w.Str(p.charId);
                w.Bool(p.tapJump);
                w.Bool(p.cStickTilt);
                w.U8(p.skin);
                w.U8(p.skin2);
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
                s.players.Add(new Player { charId = r.Str(), tapJump = r.Bool(), cStickTilt = r.Bool(), skin = r.U8(), skin2 = r.U8() });
            return s;
        }

        // The world both machines build (solo battle: everyone on a team of their own).
        public WorldConfig ToConfig()
        {
            var cfg = new WorldConfig
            {
                stageId = stageId, seed = seed, stocks = stocks, platforms = platforms, battlefield = battlefield, flat = flat, layout = layout, hazards = hazards, items = items,
                timeBattle = timeBattle, timeLimit = timeLimit, surge = surge, surgeRate = surgeRate, launchRate = launchRate,
                movement = movement, supers = supers,
            };
            foreach (var p in players) cfg.players.Add(new PlayerConfig { charId = p.charId, tapJump = p.tapJump, cStickTilt = p.cStickTilt });
            return cfg;
        }
    }
}
