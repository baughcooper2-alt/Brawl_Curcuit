// The shapes a stage can be fought on. Each stage has one of its own (stage JSON "layout"; none: its platforms as built) and any
// other can be picked for it on the stage select (WorldConfig.layout). A layout is worked out from the stage's own three platforms
// (left, right, centre: the pieces its modelled set has), moved, resized or taken away, and its main deck, made wider or narrower;
// the set's own pieces follow (View SceneryStage.FitLayout).
//
// Lifts: platforms that glide to and fro on a clock (SimWorld.liftFrame), carrying whoever stands on them (SimWorld.TickLifts).
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    // A platform that moves: from its place (Surface) out to dx, dy and back, once every period ticks, starting phase of the way in.
    public class LiftDef
    {
        public int platform;    // which of the stage's platforms
        public double dx, dy, phase;
        public int period = 600;

        // How far out it is at tick t, 0..1..0: easing off at both ends. (Plain sums: the same on every machine.)
        public double At(int t)
        {
            double u = (double)t / period + phase;
            u -= Math.Floor(u);
            u = u < 0.5 ? u * 2 : 2 - u * 2;
            return u * u * (3 - 2 * u);
        }
    }

    public static class StageLayouts
    {
        // In the stage select's order. "": the stage's own.
        public static readonly string[] Ids = { "", "triangle", "flat", "pair", "wide", "small", "glide", "lifts", "stairs" };
        static readonly string[] Names = { "STAGE'S OWN", "THREE PLATFORMS", "FLAT", "TWO PLATFORMS", "WIDE", "SMALL", "GLIDER", "LIFTS", "STAIRS" };

        public static string Name(string id) => Names[Math.Max(0, Array.IndexOf(Ids, id ?? ""))];
        public static string Clean(string id) => Array.IndexOf(Ids, id ?? "") > 0 ? id : "";
        // The layout a stage is fought on with `id` picked: the stage's own when none is.
        public static string Played(string stage, string id)
        {
            id = Clean(id);
            if (id == "" && !string.IsNullOrEmpty(stage)) id = Clean(GameData.Stage(stage)?.ownLayout);
            return id == "" ? "triangle" : id;
        }
        // The next one along for a stage: its own is picked as "", so that every other stage keeps its own too.
        public static string Next(string stage, string id, int by)
        {
            int n = Ids.Length - 1, i = Array.IndexOf(Ids, Played(stage, id)) - 1;
            string to = Ids[1 + ((i + by) % n + n) % n];
            return to == Played(stage, "") ? "" : to;
        }

        // The stage in the layout asked for (its own when none is). Only for a floating deck with its three platforms: walk-offs,
        // closed stages and the training floor are left as they are, but for FLAT.
        public static StageDef Apply(StageDef st, string id)
        {
            id = Clean(id);
            if (id == "") id = Clean(st.ownLayout);
            if (id == "") return st;
            if (id == "flat") return st.WithoutPlatforms();
            if (st.WalkOff || st.Closed || st.solids.FindAll(o => !o.stand).Count != 1 || st.platforms.Count != 3) return st;

            var s = st.ShallowCopy();
            var deck = st.solids[0];
            var (L, R, C) = (st.platforms[0], st.platforms[1], st.platforms[2]);
            double half = (deck.x2 - deck.x1) / 2, mid = (deck.x1 + deck.x2) / 2, low = Math.Max(L.y, 27), high = Math.Max(C.y, 54), reach = half; // (over the tallest fighter's head)
            double wide = (L.x2 - L.x1) / 2; // (half a platform)
            var put = new List<Surface>();
            var pieces = new List<int>();
            var lifts = new List<LiftDef>();
            void Put(int piece, double x, double y, double w) { put.Add(new Surface { x1 = mid + x - w, x2 = mid + x + w, y = y, solidIndex = -1 }); pieces.Add(piece); }
            switch (id)
            {
                case "triangle":
                    Put(0, (L.x1 + L.x2) / 2 - mid, low, wide);
                    Put(1, (R.x1 + R.x2) / 2 - mid, low, wide);
                    Put(2, (C.x1 + C.x2) / 2 - mid, high, wide);
                    break;
                case "pair":
                    Put(0, -44, low + 1, wide * 1.12);
                    Put(1, 44, low + 1, wide * 1.12);
                    break;
                case "wide":
                    reach = half + 26;
                    Put(0, -68, low, wide);
                    Put(1, 68, low, wide);
                    Put(2, 0, high, wide * 1.35);
                    break;
                case "small":
                    reach = half - 22;
                    Put(2, 0, low + 1, wide * 1.15);
                    break;
                case "glide":
                    Put(2, -50, low + 1, wide * 1.1);
                    lifts.Add(new LiftDef { platform = 0, dx = 100, period = 720 });
                    break;
                case "lifts":
                    Put(0, -48, 14, wide);
                    Put(1, 48, 14, wide);
                    // (both set off from halfway, level with each other and clear of everyone's heads: one up, the other down)
                    lifts.Add(new LiftDef { platform = 0, dy = 44, period = 600, phase = 0.25 });
                    lifts.Add(new LiftDef { platform = 1, dy = 44, period = 600, phase = 0.75 });
                    break;
                case "stairs":
                    Put(0, -48, low - 3, wide);
                    Put(2, 0, (low + high) / 2, wide);
                    Put(1, 48, high, wide);
                    break;
            }
            s.layout = id;
            s.platforms = put;
            s.pieces = pieces;
            s.lifts = lifts;
            s.deckScale = reach / half;
            double grow = reach - half;
            s.solids = new List<Solid> { new Solid { x1 = mid - reach, x2 = mid + reach, y1 = deck.y1, y2 = deck.y2, ledges = deck.ledges } };
            s.surfaces = new List<Surface> { new Surface { x1 = mid - reach, x2 = mid + reach, y = deck.y2, solid = true, solidIndex = 0 } };
            for (int i = 1; i < st.solids.Count; i++) // (what holds the deck up, stretched with it as its model is)
            {
                var o = st.solids[i];
                s.solids.Add(new Solid { x1 = mid + (o.x1 - mid) * s.deckScale, x2 = mid + (o.x2 - mid) * s.deckScale, y1 = o.y1, y2 = o.y2, stand = true });
                s.surfaces.Add(StageDef.TopOf(s.solids[i], i));
            }
            s.ledges = new List<Ledge>();
            if (deck.ledges)
            {
                s.ledges.Add(new Ledge { x = mid - reach, y = deck.y2, side = -1, solidIndex = 0 });
                s.ledges.Add(new Ledge { x = mid + reach, y = deck.y2, side = 1, solidIndex = 0 });
            }
            foreach (var p in put) s.surfaces.Add(new Surface { x1 = p.x1, x2 = p.x2, y = p.y, solid = false, solidIndex = -1 });
            if (grow != 0)
            {
                // the knockout lines and the camera keep their distance from the edges; everyone starts as far in from them
                s.blast = new StageRect { left = st.blast.left - grow, right = st.blast.right + grow, top = st.blast.top, bottom = st.blast.bottom };
                s.camera = new StageRect { left = st.camera.left - grow, right = st.camera.right + grow, top = st.camera.top, bottom = st.camera.bottom };
                s.spawns = st.spawns.ConvertAll(p => new SpawnPoint { x = mid + (p.x - mid) * s.deckScale, y = p.y, facing = p.facing });
            }
            return s;
        }
    }

    public partial class SimWorld
    {
        public string layout = "";   // WorldConfig.layout
        public int liftFrame;        // the lifts' clock: play alone moves it on (not the countdown, nor a held ultimate)

        // The lifts move on, and whoever stands on one goes with it (up and down: the surface they're on does that, Physics).
        void TickLifts()
        {
            var g = Stage;
            if (g.lifts == null || g.lifts.Count == 0) return;
            liftFrame++;
            var b = BaseStage;
            foreach (var l in g.lifts)
            {
                int surf = b.solids.Count + l.platform;
                double was = g.surfaces[surf].x1, wasY = g.surfaces[surf].y;
                SetLift(g, b, l);
                double by = g.surfaces[surf].x1 - was;
                var s = g.surfaces[surf];
                foreach (var f in fighters) if (f.grounded && f.groundId == surf) { f.x += by; f.y = s.y; }
                // (and what lies on it: traps, puddles, dropped things)
                bool On(double x, double y) => x >= s.x1 - by && x <= s.x2 - by && Math.Abs(y - wasY) < 0.6;
                foreach (var p in projectiles) if (p.vx == 0 && p.vy == 0 && On(p.x, p.y)) { p.x += by; p.y += s.y - wasY; }
                foreach (var p in puddles) if (On(p.x, p.y)) { p.x += by; p.y = s.y; }
            }
        }

        void SyncLifts()
        {
            if (geo.lifts == null || geo.lifts.Count == 0) return;
            var b = BaseStage;
            foreach (var l in geo.lifts) SetLift(geo, b, l);
        }

        void SetLift(StageDef g, StageDef b, LiftDef l)
        {
            double k = l.At(liftFrame), k0 = l.At(liftFrame - 1);
            var from = b.platforms[l.platform];
            var s = g.surfaces[b.solids.Count + l.platform];
            var p = g.platforms[l.platform];
            s.x1 = p.x1 = from.x1 + l.dx * k;
            s.x2 = p.x2 = from.x2 + l.dx * k;
            s.y = p.y = from.y + l.dy * k;
            s.rise = l.dy * (k - k0);
        }
    }
}
