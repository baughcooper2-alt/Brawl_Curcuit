// =============================================================================
// Lockstep.cs - delay-based lockstep for an online match: both machines play the same ticks with the same inputs.
// What you press now is played `delay` ticks later, on both machines; in the meantime it travels to the other one.
// A tick is played only once both players' inputs for it are in (Ready); if the other's haven't come yet the game
// waits (Stalled). Ticks 0 .. delay-1 are no input for anyone. The world never needs copying: nothing is guessed.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public sealed class Lockstep
    {
        public const int Window = 1024;     // ticks kept per player (a match stalls long before it gets that far apart)
        const int MaxPerPacket = 64;        // ticks sent in one INPUT packet (from the oldest the other hasn't acked)

        public readonly int players, local, delay;
        readonly InputFrame[,] buf;
        readonly int[] have;                // the newest tick whose input is in, per player (all of them up to it)
        int acked = -1;                     // the newest of our ticks the other machine has (it tells us)
        public int next;                    // the next tick to play

        public Lockstep(int players, int local, int delay)
        {
            this.players = players;
            this.local = local;
            this.delay = Math.Max(1, delay);
            buf = new InputFrame[players, Window];
            have = new int[players];
            for (int p = 0; p < players; p++) have[p] = this.delay - 1; // (the first ticks: nobody's pressed anything yet)
        }

        public int Have(int port) => have[port];

        // Our input for the tick `delay` ahead isn't in yet: poll it (AddLocal) before trying to play.
        public bool NeedLocal => have[local] < next + delay;

        public void AddLocal(InputFrame f)
        {
            int t = have[local] + 1;
            buf[local, t % Window] = NetInput.RoundTrip(f); // (exactly what the other machine will read)
            have[local] = t;
        }

        public bool Ready
        {
            get
            {
                for (int p = 0; p < players; p++) if (have[p] < next) return false;
                return true;
            }
        }

        // The inputs for the next tick, in port order (call when Ready); moves on a tick.
        public InputFrame[] Take()
        {
            var a = new InputFrame[players];
            for (int p = 0; p < players; p++) a[p] = buf[p, next % Window];
            next++;
            return a;
        }

        // How many ticks ahead of us the other machine's inputs are (more than the delay: we're behind and can run a
        // tick extra to catch up).
        public int RemoteLead
        {
            get
            {
                int lead = int.MaxValue;
                for (int p = 0; p < players; p++) if (p != local) lead = Math.Min(lead, have[p] - next);
                return lead == int.MaxValue ? 0 : lead;
            }
        }

        // Ours, from the oldest tick the other hasn't acked (at most MaxPerPacket), then our acks of theirs.
        public void WriteInputs(NetWriter w)
        {
            int first = Math.Max(acked + 1, have[local] - MaxPerPacket + 1);
            first = Math.Max(first, 0);
            int count = Math.Max(0, have[local] - first + 1);
            w.U8(local);
            w.I32(first);
            w.U8(count);
            for (int i = 0; i < count; i++) NetInput.Write(w, buf[local, (first + i) % Window]);
            for (int p = 0; p < players; p++) w.I32(have[p]);
        }

        // Theirs: each tick that follows on from what we have is stored (repeats and gaps are left; the next packet
        // fills them). Their ack of ours moves `acked` on.
        public bool ReadInputs(ref NetReader r)
        {
            int port = r.U8(), first = r.I32(), count = r.U8();
            if (!r.ok || port == local || port < 0 || port >= players) return false;
            for (int i = 0; i < count; i++)
            {
                var f = NetInput.Read(ref r);
                if (!r.ok) return false;
                int t = first + i;
                if (t == have[port] + 1 && t - next < Window) { buf[port, t % Window] = f; have[port] = t; }
            }
            for (int p = 0; p < players; p++)
            {
                int h = r.I32();
                if (r.ok && p == local && h > acked) acked = Math.Min(h, have[local]);
            }
            return r.ok;
        }
    }
}
