using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    // Controller-first menus: something is always focused, and the stick / d-pad moves the focus to the nearest box in
    // that direction. No drawing and no Unity here, so the checks can run it (Tests/Editor/MenuNavChecks.cs); the menus
    // (Runtime/UI/GameUI.Hub*.cs) register their boxes each frame and ask this where the focus goes.
    public static class FocusNav
    {
        public struct Item
        {
            public float x, y, w, h;
            public Item(float x, float y, float w, float h) { this.x = x; this.y = y; this.w = w; this.h = h; }
            public float Cx => x + w / 2;
            public float Cy => y + h / 2;
        }

        // How far off the pushed direction a box may sit and still be reached (tan of the half-angle: about 55 degrees).
        const float Cone = 1.45f;

        // The box to move to from `from` when pushing (dx, dy) (screen space: y runs down), or -1 if nothing lies that
        // way. Nearest along the push wins, with sideways distance counting double; the focus never wraps around.
        public static int Step(IList<Item> items, int from, int dx, int dy)
        {
            if (items == null || from < 0 || from >= items.Count || (dx == 0 && dy == 0)) return -1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            float ux = dx / len, uy = dy / len;
            var a = items[from];
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (i == from) continue;
                var b = items[i];
                // measure from the nearest edges along the push, so a wide box beside a narrow one still lines up
                float vx = b.Cx - a.Cx, vy = b.Cy - a.Cy;
                float along = vx * ux + vy * uy;
                if (along <= 1e-3f) continue;
                float side = Math.Abs(vx * -uy + vy * ux);
                // overlap across the push counts as lined up
                float spanA = Math.Abs(uy) > 0.5f ? a.w : a.h, spanB = Math.Abs(uy) > 0.5f ? b.w : b.h;
                float slack = (spanA + spanB) / 2;
                float off = Math.Max(0, side - slack * 0.5f);
                if (off > along * Cone) continue;
                float score = along + off * 2;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        // A grid of slots (row-major, `cols` wide) where only `filled` ones can be focused: the next filled slot that
        // way along the row / column, else the nearest filled slot further on in that direction. Stays put if none.
        public static int GridStep(bool[] filled, int cols, int from, int dx, int dy)
        {
            if (filled == null || cols <= 0 || from < 0 || from >= filled.Length) return from;
            var items = new List<Item>();
            var map = new List<int>();
            int fromItem = -1;
            for (int i = 0; i < filled.Length; i++)
            {
                if (!filled[i] && i != from) continue;
                if (i == from) fromItem = items.Count;
                items.Add(new Item(i % cols, i / cols, 1, 1));
                map.Add(i);
            }
            int s = Step(items, fromItem, dx, dy);
            return s < 0 ? from : map[s];
        }

        // The first filled slot (-1 if none).
        public static int FirstFilled(bool[] filled)
        {
            for (int i = 0; i < filled.Length; i++) if (filled[i]) return i;
            return -1;
        }
    }

    // The character select's rules, with no drawing: two to four seats (Add / Remove), a honeycomb of fifteen where only filled slots can be
    // focused, each seat's focus independent of its pick, A to pick then A again to be ready, B to step back (unready,
    // then unpick, then leave). Every seat but P1's is a CPU until a player joins it; once P1 is ready, P1's input picks for the CPUs, one after another.
    // Seats may pick the same fighter. Runtime/UI/GameUI.HubSelect.cs draws it; Tests/Editor/MenuNavChecks.cs checks it.
    public sealed class PickFlow
    {
        public const int Slots = 15, MaxSeats = 4;

        // The honeycomb: six columns of 3, 2, 3, 2, 3 and 2 cells, every other one half a cell lower. A slot's column, and how far
        // down it is in half cells; the first thirteen run left to right, top to bottom, and the sixth column came after them (nobody moved).
        public const int Columns = 6, HalfRows = 6;
        static readonly int[] cellX = { 0, 2, 4, 1, 3, 0, 2, 4, 1, 3, 0, 2, 4, 5, 5 }, cellY = { 0, 0, 0, 1, 1, 2, 2, 2, 3, 3, 4, 4, 4, 1, 3 };
        public static int CellX(int slot) => cellX[slot];
        public static int CellY(int slot) => cellY[slot];

        // The filled slot next to `from` that way, or `from` if there is none. Up and down stay in the column. Left and right go to
        // the next column, whose cells sit half a cell higher and lower: a push along the honeycomb keeps to one zigzag line.
        public int CellStep(int from, int dx, int dy)
        {
            if (from < 0 || from >= Slots) return from;
            int x = cellX[from], y = cellY[from];
            int At(int cx, int cy) { for (int i = 0; i < Slots; i++) if (cellX[i] == cx && cellY[i] == cy && slots[i] != null) return i; return -1; }
            if (dx == 0)
            {
                for (int cy = y + 2 * dy; dy != 0 && cy >= 0 && cy < HalfRows; cy += 2 * dy) { int i = At(x, cy); if (i >= 0) return i; }
                return from;
            }
            int first = y % 2 == 0 ? y + 1 : y - 1;
            int a = At(x + dx, first), b = At(x + dx, 2 * y - first);
            if (a >= 0 || b >= 0) return a >= 0 ? a : b;
            // (a gap there: the nearest one further on)
            int best = from, score = int.MaxValue;
            for (int i = 0; i < Slots; i++)
            {
                int ax = (cellX[i] - x) * dx, ay = Math.Abs(cellY[i] - y);
                if (slots[i] == null || ax <= 0 || ax * 2 + ay * 3 >= score) continue;
                score = ax * 2 + ay * 3; best = i;
            }
            return best;
        }

        public sealed class Seat
        {
            public bool cpu = true;  // no human in this seat (P1's input picks for it)
            public int focus;
            public string pick;      // null: nothing picked
            public bool ready;
        }

        public enum Out { None, Moved, Picked, Readied, Unreadied, Unpicked, Leave, Blocked, Start }

        public readonly string[] slots = new string[Slots];
        public readonly Seat[] seats = { new Seat { cpu = false }, new Seat(), new Seat(), new Seat() };
        public int Count { get; private set; } = 2; // the seats in play: seats[0 .. Count - 1]

        public PickFlow(IList<string> roster)
        {
            for (int i = 0; i < Slots && roster != null && i < roster.Count; i++) slots[i] = roster[i];
            Reset();
        }

        public bool[] Filled
        {
            get
            {
                var f = new bool[Slots];
                for (int i = 0; i < Slots; i++) f[i] = slots[i] != null;
                return f;
            }
        }

        // Back to nobody picked, both foci on their own first fighter (P2's on the second, when there is one).
        public void Reset()
        {
            int first = Math.Max(0, FocusNav.FirstFilled(Filled));
            for (int s = 0; s < seats.Length; s++)
            {
                seats[s].pick = null;
                seats[s].ready = false;
                seats[s].focus = first;
            }
            for (int s = 1; s < seats.Length; s++) if (slots[s] != null) seats[s].focus = s;
        }

        // One more seat (a CPU, nothing picked): its number, or -1 with every seat taken.
        public int Add()
        {
            if (Count >= MaxSeats) return -1;
            var s = seats[Count];
            s.cpu = true;
            s.pick = null;
            s.ready = false;
            s.focus = slots[Count] != null ? Count : Math.Max(0, FocusNav.FirstFilled(Filled));
            return Count++;
        }

        // Seat `seat` goes and the ones after it move up. Never P1's, and never below two.
        public bool Remove(int seat)
        {
            if (Count <= 2 || seat < 1 || seat >= Count) return false;
            var gone = seats[seat];
            for (int s = seat; s < MaxSeats - 1; s++) seats[s] = seats[s + 1];
            seats[MaxSeats - 1] = gone;
            Count--;
            return true;
        }

        public bool AllReady
        {
            get
            {
                for (int s = 0; s < Count; s++) if (seats[s].pick == null || !seats[s].ready) return false;
                return true;
            }
        }

        // The seat a human's input drives: their own; for a ready P1 the first CPU still to pick for, else the last CPU.
        public int Active(int human)
        {
            if (human != 0 || !seats[0].ready) return human;
            int last = 0;
            for (int s = 1; s < Count; s++)
            {
                if (!seats[s].cpu) continue;
                if (!seats[s].ready) return s;
                last = s;
            }
            return last;
        }

        public Out Move(int seat, int dx, int dy)
        {
            var s = seats[seat];
            if (s.ready) return Out.Blocked;
            int to = CellStep(s.focus, Math.Sign(dx), dx != 0 ? 0 : Math.Sign(dy));
            if (to == s.focus) return Out.Blocked;
            s.focus = to;
            return Out.Moved;
        }

        public Out Confirm(int seat)
        {
            var s = seats[seat];
            if (s.ready) return AllReady ? Out.Start : Out.None;
            string id = s.focus >= 0 && s.focus < Slots ? slots[s.focus] : null;
            if (id == null) return Out.Blocked;
            if (s.pick != id || (s.cpu && seat > 0))
            {
                bool first = s.pick != id;
                s.pick = id;
                if (s.cpu && seat > 0) { s.ready = true; return Out.Readied; } // (a CPU is ready as soon as it's picked for)
                if (first) return Out.Picked;
            }
            s.ready = true;
            return Out.Readied;
        }

        public Out Back(int seat)
        {
            var s = seats[seat];
            if (s.cpu && seat > 0)
            {
                // the CPU's picker: unpick it, else the CPU before it, else hand back to P1 unready
                if (s.pick != null) { s.pick = null; s.ready = false; return Out.Unpicked; }
                for (int p = seat - 1; p > 0; p--)
                    if (seats[p].cpu) { seats[p].pick = null; seats[p].ready = false; return Out.Unpicked; }
                seats[0].ready = false;
                return Out.Unreadied;
            }
            if (s.ready) { s.ready = false; return Out.Unreadied; }
            if (s.pick != null) { s.pick = null; return Out.Unpicked; }
            return Out.Leave;
        }

        // A player joins a CPU's seat (it stops being a CPU and starts over).
        public void Join(int seat)
        {
            var s = seats[seat];
            if (!s.cpu) return;
            s.cpu = false;
            s.pick = null;
            s.ready = false;
        }

        // A player leaves: their seat is a CPU again.
        public void Drop(int seat)
        {
            if (seat == 0) return;
            var s = seats[seat];
            s.cpu = true;
            s.pick = null;
            s.ready = false;
        }
    }
}
