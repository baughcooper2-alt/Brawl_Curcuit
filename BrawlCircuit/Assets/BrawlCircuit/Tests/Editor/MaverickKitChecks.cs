// =============================================================================
// MaverickKitChecks.cs - Maverick's kit (data/characters/maverick.json; Sim/Engine/Maverick.cs; the owner's list is docs/maverick-moveset.md):
// every listed move there with a clip key of its own, and each of his own rules doing what the list says.
// Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class MaverickKitChecks
    {
        static readonly string[] Moves =
        {
            "jab1", "jab2", "rapidJab", "dashAttack", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair", "dairLand",
            "grab", "dashGrab", "pivotGrab", "pummel", "fthrow", "bthrow", "uthrow", "dthrow", "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack",
            "nspecial", "nspecialAir", "bombDry", "bombDryAir", "sspecial", "sspecialAir", "uspecial", "dspecial", "dspecialAir", "diveHit", "diveLand",
            "super2", "breaker", "breakerThrow", "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, string foe = "darwin", bool supers = false, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "maverick" });
            cfg.players.Add(new PlayerConfig { charId = foe });
            var w = SimWorld.Create(cfg);
            Run(w, 90);
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.x = a.prevX = 0; a.facing = 1;
            b.x = b.prevX = gap; b.facing = -1;
            a.invincible = b.invincible = 0;
            return w;
        }

        const double Fresh = 1.2 * 1.05; // (1v1, and a move he hasn't just used)

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        static void Drive(SimWorld w, int n, Func<int, InputFrame> p0, Action each = null, Func<int, InputFrame> p1 = null)
        {
            var inp = new InputFrame[2];
            for (int k = 0; k < n; k++)
            {
                inp[0] = p0(k);
                inp[1] = p1 != null ? p1(k) : InputFrame.Neutral;
                w.Step(inp);
                each?.Invoke();
            }
        }

        static void Run(SimWorld w, int n, Action each = null) => Drive(w, n, k => InputFrame.Neutral, each);

        static void Lift(Fighter f, double y)
        {
            f.y = f.prevY = y; f.vx = f.vy = 0;
            f.grounded = false; f.groundId = -1; f.jumpsUsed = 1;
            f.EnterState(FState.AIR);
        }

        static bool Hurt(Fighter f) => f.state == FState.HITSTUN || f.state == FState.TUMBLE;

        // A move of his on somebody `gap` away (up: both that high): what it does, and the hits it took.
        static double Blow(string move, double gap, double up = 0, int frames = 90, double foeUp = 0)
        {
            var w = World(gap);
            var a = w.fighters[0];
            var b = w.fighters[1];
            if (up > 0) Lift(a, up);
            if (up + foeUp > 0) Lift(b, up + foeUp);
            string kind = GameData.Character("maverick").Move(move).kind;
            a.EnterState(kind == "air" ? FState.AIR_ATTACK : kind == "special" ? FState.SPECIAL : FState.ATTACK, move);
            Run(w, frames);
            return b.percent;
        }

        public static string EveryMove()
        {
            var c = GameData.Character("maverick");
            var anims = new HashSet<string>();
            foreach (var id in Moves)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            if (c.moves.Count != Moves.Length) return "he has moves that aren't on the list";
            var w = World(11);
            var seen = new List<string>();
            int hits = 0;
            Drive(w, 150, k => I(0, 0, k < 12 ? (k % 6 == 0 ? Btn.Attack : 0) : k < 100 ? Btn.Attack : 0), () =>
            {
                var f = w.fighters[0];
                if (f.move != null && f.state == FState.ATTACK && (seen.Count == 0 || seen[seen.Count - 1] != f.move)) seen.Add(f.move);
                foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && e.move == "rapidJab") hits++;
            });
            if (string.Join(",", seen.Take(3)) != "jab1,jab2,rapidJab") return "the jab goes " + string.Join(",", seen);
            if (hits < 8) return "the rapid jab hits " + hits + " times";
            foreach (var (move, gap, up, off) in new[] { ("dashAttack", 26.0, 0.0, 0.0), ("ftilt", 15.0, 0, 0), ("utilt", 4.0, 0, 0), ("dtilt", 11.0, 0, 0), ("fsmash", 16.0, 0, 0), ("usmash", 2.0, 0, 0), ("dsmash", 14.0, 0, 0), ("dsmash", -14.0, 0, 0),
                ("nair", 8.0, 60, 0), ("fair", 14.0, 60, 0), ("bair", -13.0, 60, 0), ("uair", 0.0, 60, 14), ("dair", 0.0, 60, -20), ("ledgeAttack", 14.0, 0, 0), ("getupAttack", 11.0, 0, 0), ("getupAttack", -11.0, 0, 0) })
                if (Blow(move, gap, up, 90, off) <= 0) return $"{move} misses somebody {gap} away";
            return null;
        }

        // The owner: he doesn't crawl. Ducked with the stick to the side he stays where he is.
        public static string NoCrawl()
        {
            var w = World(80);
            var a = w.fighters[0];
            Drive(w, 20, k => I(0, -0.9));
            if (a.state != FState.CROUCH) return "he's in " + a.state;
            double x = a.x;
            Drive(w, 60, k => I(0.6, -0.8));
            return Math.Abs(a.x - x) > 0.5 ? "ducked he goes " + (a.x - x) : null;
        }

        public static string Rack()
        {
            // held in the air: all four, one every eight frames, then nothing
            var w = World(80);
            var a = w.fighters[0];
            if (a.bombs != 4) return "he starts with " + a.bombs;
            Lift(a, 120);
            var at = new List<int>();
            int now = 0;
            Drive(w, 60, k => I(0, 0, Btn.Special), () => { now++; foreach (var e in w.events) if (e.type == "projectile" && e.id == "bomb") at.Add(now); });
            if (at.Count != 4) return "held he drops " + at.Count;
            for (int i = 1; i < 4; i++) if (at[i] - at[i - 1] != 8) return "bombs " + string.Join(",", at);
            if (a.bombs != 0) return "the rack says " + a.bombs;
            Run(w, 2);
            Lift(a, 120);
            Drive(w, 3, k => I(0, 0, k == 0 ? Btn.Special : 0));
            if (a.move != "bombDryAir") return "empty in the air he does " + a.move;
            // on the ground: dry too, then one every 45 frames standing or walking, and no more than four
            w = World(80);
            a = w.fighters[0];
            a.bombs = 0;
            Drive(w, 2, k => I(0, 0, k == 0 ? Btn.Special : 0));
            if (a.move != "bombDry") return "empty on the ground he does " + a.move;
            Run(w, 50);
            a.bombs = 0; a.bombWait = 45;
            int first = -1, last = -1, n = 0, t = 0;
            Drive(w, 45 * 4 + 30, k => I(k % 60 < 30 ? 0.5 : -0.5), () => { t++; foreach (var e in w.events) if (e.type == "mavReload") { if (first < 0) first = t; last = t; n++; } });
            if (n != 4 || first != 45 || last != 180) return $"{n} back, the first after {first}, the last after {last}";
            // up on a platform: none
            w = World(80, stage: "canopy");
            a = w.fighters[0];
            Lift(a, 60); a.jumpsUsed = 0;
            Run(w, 60);
            if (!a.grounded || a.y < 50) return "not on the platform: " + a.y;
            a.bombs = 0; a.bombWait = 45;
            Run(w, 120);
            if (a.bombs != 0) return "he reloads on a platform";
            // a hit starts it over
            w = World(12);
            a = w.fighters[0];
            a.bombs = 0; a.bombWait = 45;
            w.fighters[1].EnterState(FState.ATTACK, "jab1");
            int back = -1, struck = -1; t = 0;
            Run(w, 120, () => { t++; foreach (var e in w.events) { if (e.type == "hit" && e.port == 0 && struck < 0) struck = t; if (e.type == "mavReload" && back < 0) back = t; } });
            if (struck < 0) return "Darwin's jab misses him";
            return back - struck < 45 ? $"hit on {struck}, a bomb's back on {back}" : null;
        }

        // Straight down, keeping his drift; off on the first thing; the ring is where it lands.
        public static string Bombs()
        {
            foreach (double drift in new[] { 0.0, 0.9 })
            {
                var w = World(80);
                var a = w.fighters[0];
                Lift(a, 70);
                a.vx = drift;
                double rx = double.NaN, bx = double.NaN, by = 0;
                Drive(w, 90, k => I(drift > 0 && k > 0 ? 0.74 : 0, 0, k == 0 ? Btn.Special : 0), () =>
                {
                    var p = w.projectiles.Find(q => q.id == "bomb");
                    if (p != null && double.IsNaN(rx) && w.BombLands(p.x, p.y, p.vx, p.vy, GameData.Character("maverick").projectiles["bomb"].gravity, out double lx, out _)) rx = lx;
                    foreach (var e in w.events) if (e.type == "explode") { bx = e.x; by = e.y; }
                });
                if (double.IsNaN(bx)) return "the bomb never goes off";
                if (Math.Abs(by) > 1) return "it goes off at " + by;
                if (Math.Abs(bx - rx) > 1.5) return $"the ring's at {rx:0.0}, it lands at {bx:0.0}";
                if (drift == 0 && Math.Abs(bx - 4.4) > 0.5) return "it doesn't fall straight: " + bx;
                if (drift > 0 && bx < 15) return "it doesn't keep his drift: " + bx;
            }
            var t = World(4.4, "kaiser");
            Lift(t.fighters[0], 60);
            Drive(t, 70, k => I(0, 0, k == 0 ? Btn.Special : 0));
            if (Math.Abs(t.fighters[1].percent - 7 * Fresh) > 0.2) return "a bomb does " + t.fighters[1].percent;
            // the lob, on the ground
            for (double gap = 24; gap <= 60; gap += 4)
            {
                t = World(gap, "kaiser");
                Drive(t, 90, k => I(0, 0, k == 0 ? Btn.Special : 0));
                if (t.fighters[1].percent > 0) return t.fighters[0].bombs != 3 && t.fighters[0].bombs != 4 ? "the lob costs " + (4 - t.fighters[0].bombs) : null;
            }
            return "the lob hits nobody";
        }

        public static string Glide()
        {
            var w = World(80);
            var a = w.fighters[0];
            Lift(a, 130);
            int n = 0;
            double worst = 0;
            Drive(w, 160, k => I(0.5, 0, Btn.Jump), () => { if (a.gliding) { n++; if (n > 12) worst = Math.Min(worst, a.vy); } });
            if (n != 90) return "he glides for " + n + " frames";
            if (worst < -0.7) return "gliding he falls at " + worst;
            // attacking ends it, and he can
            w = World(80);
            a = w.fighters[0];
            Lift(a, 130);
            Drive(w, 40, k => I(0, 0, Btn.Jump | (k == 30 ? Btn.Attack : 0)));
            return a.state != FState.AIR_ATTACK || a.gliding ? "an attack out of it: " + a.state : null;
        }

        // ▲: the further he's dropped, the harder, up to 8.
        public static string Altitude()
        {
            var c = GameData.Character("maverick");
            double Drop(string move, double high, double gap, double fallen)
            {
                var w = World(gap, "kaiser");
                var a = w.fighters[0];
                Lift(a, high);
                a.dropFrom = high + fallen;
                a.vy = -0.1;
                a.EnterState(move == "dair" ? FState.AIR_ATTACK : FState.SPECIAL, move);
                double got = 0;
                Run(w, 80, () => { foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && e.move == move) got = Math.Max(got, e.dmg); });
                return got;
            }
            double low = Drop("dair", 30, 0, 0), far = Drop("dair", 30, 0, 200), most = (c.Move("dair").hitboxes[0].dmg * 1.05 + 8) * 1.2;
            if (low <= 0) return "the down air misses";
            if (Math.Abs(far - most) > 0.3 || low > far - 3) return $"the down air: {low:0.0} from here, {far:0.0} from way up, not {most:0.0}";
            // his dive: from its own top
            double near = 0, deep = 0;
            for (double gap = 4; gap < 40; gap += 3) { near = Math.Max(near, Drop("dspecialAir", 22, gap, 0)); deep = Math.Max(deep, Drop("dspecialAir", 75, gap, 0)); }
            if (Math.Abs(deep - (11 * 1.05 + 8) * 1.2) > 0.3 || near <= 0 || near > deep - 2) return $"the dive: {near:0.0} from low down, {deep:0.0} from high up, not {(11 * 1.05 + 8) * 1.2:0.0}";
            return null;
        }

        // The owner: he faces away from the way it's pressed, goes that way back first, takes 5, does 18, and is slow to get up.
        public static string Backblast()
        {
            foreach (int way in new[] { 1, -1 })
            {
                var w = World(way * 26, "kaiser");
                var a = w.fighters[0];
                a.facing = 1;
                int busy = 0, faced = 0;
                double most = 0;
                Drive(w, 130, k => I(k < 4 ? way : 0, 0, k == 0 ? Btn.Special : 0), () =>
                {
                    if (a.state == FState.SPECIAL && a.move == "sspecial") { busy++; faced = a.facing; most = Math.Max(most, a.x * way); }
                });
                if (busy < 90) return "it's " + busy + " frames";
                if (faced != -way) return "he faces the way he goes";
                if (most < 24) return "it throws him " + most;
                if (Math.Abs(a.percent - 5) > 0.01) return "it costs him " + a.percent;
                if (Math.Abs(w.fighters[1].percent - 18 * Fresh) > 0.3) return "whoever's in his way takes " + w.fighters[1].percent;
            }
            // whoever is caught in the blast itself, on the other side
            var t = World(-10, "kaiser");
            Drive(t, 60, k => I(k < 4 ? 1 : 0, 0, k == 0 ? Btn.Special : 0));
            return Math.Abs(t.fighters[1].percent - 18 * Fresh) > 0.3 ? "the blast does " + t.fighters[1].percent : null;
        }

        // The owner: in the air a very quick swoop, worth using.
        public static string Swoop()
        {
            var w = World(80);
            var a = w.fighters[0];
            a.x = a.prevX = -60;
            Lift(a, 60);
            double from = a.x, low = 60, end = 0;
            int n = 0, bombs = 0;
            Drive(w, 60, k => I(k < 3 ? 1 : 0, 0, k == 0 || k == 14 || k == 20 ? Btn.Special : 0), () =>
            {
                if (a.move == "sspecialAir" && a.state == FState.SPECIAL) { n++; low = Math.Min(low, a.y); end = a.y; if (n == 26) from = a.x - from; }
                foreach (var e in w.events) if (e.type == "projectile" && e.id == "bomb") bombs++;
            });
            var c = GameData.Character("maverick");
            if (from < c.runSpeed * 26 * 1.3) return $"26 frames of it take him {from:0.0}; running, {c.runSpeed * 26:0.0}";
            if (low > 48 || end < low + 10) return $"it isn't down and up again: {low:0.0} to {end:0.0}";
            if (bombs != 2 || a.bombs != 2) return "he lets " + bombs + " go on the way";
            return Blow("sspecialAir", 30, 60, 40, -12) <= 0 ? "it hits nobody" : null;
        }

        // The owner: sends him up high; under him, short to middle range, the wind blows them down.
        public static string Downdraft()
        {
            var w = World(80);
            var a = w.fighters[0];
            double top = 0;
            Drive(w, 90, k => I(0, k < 4 ? 1 : 0, k == 0 ? Btn.Special : 0), () => top = Math.Max(top, a.y));
            if (top < 60) return "it lifts him " + top;
            foreach (var (under, hurt) in new[] { (12.0, true), (34.0, false) })
            {
                w = World(4, "kaiser");
                a = w.fighters[0];
                var b = w.fighters[1];
                Lift(a, 90);
                Lift(b, 90 - under - 8);
                a.EnterState(FState.SPECIAL, "uspecial");
                double worst = 0;
                Run(w, 26, () => { if (b.hitlag == 0) worst = Math.Min(worst, b.vy + b.kby); if (b.hitlag == 0 && a.stateFrame > 8) b.vy = Math.Max(b.vy, -3); });
                if (hurt != b.percent > 0) return $"somebody {under} under him takes {b.percent}";
                if (!hurt && worst > -1.2) return $"the wind on somebody {under} under him: {worst:0.00}";
            }
            return null;
        }

        public static string Dive()
        {
            // off somebody: back up into the air
            var w = World(16, "kaiser");
            var a = w.fighters[0];
            Lift(a, 50);
            bool bounced = false;
            Drive(w, 70, k => I(0, k < 3 ? -1 : 0, k == 0 ? Btn.Special : 0), () => bounced |= a.move == "diveHit" && a.vy > 0.5);
            if (!bounced) return "hitting somebody he doesn't come back up";
            // a miss: his beak in the floor, a bomb gone off if he had one
            foreach (int rack in new[] { 4, 0 })
            {
                w = World(80);
                a = w.fighters[0];
                a.bombs = rack;
                int stuck = 0, bangs = 0;
                Drive(w, 130, k => I(0, k < 3 ? -1 : 0, k == 0 ? Btn.Special : 0), () => { if (a.state == FState.SPECIAL && a.move == "diveLand") stuck++; foreach (var e in w.events) if (e.type == "explode") bangs++; });
                if (stuck < 50) return "he's stuck there " + stuck + " frames";
                if (bangs != (rack > 0 ? 1 : 0)) return $"with {rack} bombs, {bangs} go off";
            }
            return null;
        }

        public static string Throws()
        {
            foreach (var (stick, move, dmg, bombs) in new[] { ((1.0, 0.0), "fthrow", 8.0, 0), ((-1.0, 0.0), "bthrow", 10.0, 0), ((0.0, 1.0), "uthrow", 9.0, 1), ((0.0, -1.0), "dthrow", 10.0, 1) })
                foreach (int rack in new[] { 4, 0 })
                {
                    var w = World(11, "kaiser");
                    var a = w.fighters[0];
                    var b = w.fighters[1];
                    a.bombs = rack; a.bombWait = 999;
                    int held = -1;
                    double high = 0, out1 = 0;
                    int left = rack;
                    Drive(w, 170, k => { if (a.state == FState.GRAB_HOLD && held < 0) held = k; return held >= 0 && k > held + 4 && k < held + 8 ? I(stick.Item1, stick.Item2) : I(0, 0, k == 0 ? Btn.Grab : 0); }, () =>
                    {
                        left = Math.Min(left, a.bombs);
                        if (Hurt(b)) { high = Math.Max(high, b.y); if (Math.Abs(b.x - a.x) > Math.Abs(out1)) out1 = b.x - a.x; }
                    });
                    if (held < 0) return "the grab misses";
                    if (Math.Abs(b.percent - dmg * Fresh) > 0.5) return $"{move} does {b.percent:0.0}, not {dmg * Fresh:0.0}";
                    if (left != Math.Max(0, rack - bombs)) return $"{move} leaves him {left} of {rack}";
                    if (move == "fthrow" && out1 < 20) return "the forward throw sends them " + out1;
                    if (move == "bthrow" && out1 > -20) return "the back throw sends them " + out1;
                    if (move == "uthrow" && high < 40) return "the up throw sends them up " + high;
                    if (move == "dthrow" && high < 30) return "the down throw bounces them up " + high;
                }
            return null;
        }

        static SimWorld Charged(double meter, double gap, string foe = "kaiser", string stage = "finalline")
        {
            var w = World(gap, foe, true, stage);
            w.fighters[0].surge = meter;
            return w;
        }

        // Two bars, two tiers: one bar does nothing. Eight bombs for 11.5 each, and somebody between two rings isn't touched.
        public static string Carpet()
        {
            var c = GameData.Character("maverick");
            if (!string.IsNullOrEmpty(c.supers?.super1)) return "he has a first super";
            foreach (int facing in new[] { 1, -1 })
            {
                var w = World(80, "duddud"); // (somebody low: a bomb goes off early on anyone tall enough to be in its way)
                var a = w.fighters[0];
                a.x = a.prevX = 20; a.facing = facing;
                a.EnterState(FState.SPECIAL, "super2");
                var falls = new List<double>();
                var rings = new List<double>();
                for (int i = 0; i < 8; i++) { w.CarpetRing(a, c, i, out double x, out _); rings.Add(x); }
                double high = 0;
                bool over = false;
                Run(w, 220, () =>
                {
                    high = Math.Max(high, a.y);
                    if (a.state == FState.SPECIAL && a.stateFrame > 60 && a.stateFrame < 128) over |= a.y > 60 && a.y < w.Stage.camera.top;
                    foreach (var e in w.events) if (e.type == "explode" && e.id == "carpetBurst") falls.Add(e.x);
                });
                if (falls.Count != 8) return falls.Count + " bombs";
                for (int i = 0; i < 8; i++) if (Math.Abs(falls[i] - rings[i]) > 1.5) return $"bomb {i} lands at {falls[i]:0.0}, its ring's at {rings[i]:0.0}";
                if (high < w.Stage.camera.top) return "he doesn't leave the screen: " + high;
                if (!over) return "he doesn't come over";
                if (!a.grounded || Math.Abs(a.x - 20) > 2) return $"afterwards he's at {a.x:0.0}, {a.y:0.0}";
                if (a.bombs != 4) return "it takes bombs off his back";
            }
            var bad = new List<string>();
            foreach (var foe in GameData.CharacterOrder)
            {
                for (int spot = 0; spot < 3; spot++)
                {
                    var w = World(0, foe, stage: spot < 2 ? "finalline" : "circuit");
                    var a = w.fighters[0];
                    var b = w.fighters[1];
                    w.CarpetRing(a, c, 3, out double x3, out _);
                    w.CarpetRing(a, c, 4, out double x4, out _);
                    // (they come in pairs: between one pair and the next everybody fits, on the narrowest floor of the roster's stages too)
                    b.x = b.prevX = spot == 0 ? x3 : (x3 + x4) / 2;
                    a.x = a.prevX = -50;
                    a.EnterState(FState.SPECIAL, "super2");
                    Run(w, 200);
                    if (spot == 0 && Math.Abs(b.percent - 11.5 * Fresh) > 0.3 && b.percent < 11.5 * Fresh) return $"in a ring {foe} takes {b.percent:0.0}";
                    if (spot > 0 && b.percent > 0) bad.Add($"{foe} {b.percent:0.0} on {w.stageId}");
                }
            }
            return bad.Count > 0 ? "hit between the rings: " + string.Join(", ", bad) : null;
        }

        // The owner: both wings slap down, either side of him, and in the air the wind under him too; whoever it catches, the scene.
        public static string Warhead()
        {
            foreach (var (gap, up, under) in new[] { (15.0, 0.0, 0.0), (-15.0, 0.0, 0.0), (0.0, 60.0, 22.0) })
            {
                var w = World(gap, "kaiser");
                var a = w.fighters[0];
                var b = w.fighters[1];
                if (up > 0) { Lift(a, up); Lift(b, up - under); }
                a.EnterState(FState.SPECIAL, "breaker");
                bool scene = false;
                double top = 0, stood = double.NaN;
                int frames = 0;
                Run(w, 1300, () =>
                {
                    foreach (var e in w.events) if (e.type == "breakerScene" && e.id == "maverick_warhead") { scene = true; top = a.y; stood = b.x; }
                    if (w.breakerBy >= 0) frames++;
                });
                if (!scene) return $"nobody's caught at {gap}, {under} under";
                if (top < 60) return "he only goes up to " + top;
                if (Math.Abs(stood - gap) > 8) return "they're taken along: " + (stood - gap);
                if (frames < 600) return "the scene holds the match " + frames + " frames";
                if (b.percent < 30 && b.stocks == 3) return "it does " + b.percent;
            }
            // through the buttons: it empties the meter, a fresh opponent lives through it, and one over 60% doesn't
            foreach (double pct in new[] { 0.0, 65 })
            {
                var w = World(12, "grudge", true, "circuit");
                var a = w.fighters[0];
                var b = w.fighters[1];
                b.percent = pct;
                a.surge = 100;
                a.surgeFull = 0;
                if (!w.TryBreaker(a)) return "a full meter doesn't start it";
                if (a.surge > 0) return "the meter isn't spent";
                Run(w, 1500);
                if (b.stocks < 3 != pct > 60) return $"at {pct}% they {(b.stocks < 3 ? "are KO'd" : "live")}";
            }
            return null;
        }

        public static string ShortFuse()
        {
            var w = World(80);
            var a = w.fighters[0];
            a.EnterState(FState.ATTACK, "fsmash");
            Run(w, 60);
            if (a.x > -4) return "it doesn't shove him back: " + a.x;
            double tap = Blow("fsmash", 16);
            w = World(16);
            w.fighters[0].EnterState(FState.ATTACK, "fsmash");
            Drive(w, 260, k => I(0, 0, Btn.Attack));
            return Math.Abs(tap - 16 * Fresh) > 0.3 || w.fighters[1].percent < 22 * Fresh - 0.3 ? $"{tap:0.0} tapped, {w.fighters[1].percent:0.0} held" : null;
        }

        // Computer players with him: nothing breaks, he hurts them, he bombs from above, and he uses his own moves.
        public static string CpusPlay()
        {
            var used = new HashSet<string>();
            int air = 0, glided = 0;
            foreach (var (foe, seed) in new[] { ("darwin", 3u), ("echo", 4u), ("darwin", 5u) })
            {
                var cfg = new WorldConfig { stageId = "circuit", seed = seed, stocks = 3, skipCountdown = true, surge = true, supers = true };
                cfg.players.Add(new PlayerConfig { charId = "maverick" });
                cfg.players.Add(new PlayerConfig { charId = foe });
                var w = SimWorld.Create(cfg);
                var cpus = new[] { new CpuController(0, 9, seed + 8), new CpuController(1, 9, seed + 9) };
                var inp = new InputFrame[2];
                for (int t = 0; t < 5400 && w.phase == "playing"; t++)
                {
                    try { inp[0] = cpus[0].Think(w); inp[1] = cpus[1].Think(w); w.Step(inp); }
                    catch (Exception e) { return $"vs {foe}, frame {t}: {e.GetType().Name}: {e.Message}"; }
                    foreach (var f in w.fighters) if (double.IsNaN(f.x) || double.IsNaN(f.y)) return $"vs {foe}, frame {t}: {f.charId} left the numbers in {f.move}";
                    var m = w.fighters[0];
                    if (m.bombs < 0 || m.bombs > 4) return $"vs {foe}, frame {t}: {m.bombs} bombs";
                    if (m.move != null) used.Add(m.move);
                    if (m.gliding) glided++;
                    foreach (var e in w.events) if (e.type == "projectile" && e.id == "bomb") air++;
                }
                if (w.fighters[1].stats.damageTaken < 60) return $"a computer Maverick hardly hurts {foe}: {w.fighters[1].stats.damageTaken:0}";
            }
            foreach (var id in new[] { "nspecialAir", "sspecial", "dspecialAir" }) if (!used.Contains(id)) return "a computer Maverick never uses " + id + ": " + string.Join(",", used);
            return air < 12 || glided < 60 ? $"he lets go of {air} bombs in the air and glides {glided} frames" : null;
        }

        // Knocked off the side, below the floor and out of jumps, a computer Maverick has his wing flap left: he gets back.
        public static string CpuReturns()
        {
            foreach (int side in new[] { -1, 1 })
            {
                var w = World(0, stage: "circuit");
                var a = w.fighters[0];
                var (x1, x2, top) = w.SolidFloor();
                w.fighters[1].x = w.fighters[1].prevX = (x1 + x2) / 2;
                Lift(a, 0);
                a.x = a.prevX = side < 0 ? x1 - 26 : x2 + 26;
                a.y = a.prevY = top - 16;
                a.jumpsUsed = 9;
                var cpu = new CpuController(0, 9, 11);
                var inp = new InputFrame[2];
                bool flapped = false, back = false;
                for (int t = 0; t < 240 && !back; t++)
                {
                    inp[0] = cpu.Think(w);
                    w.Step(inp);
                    flapped |= a.move == "uspecial";
                    back = a.grounded || a.ledgeId >= 0;
                }
                if (!back || a.stocks < 3) return $"off side {side} he doesn't get back (at {a.x - (side < 0 ? x1 : x2):0}, {a.y - top:0}, up special {flapped})";
            }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("maverick: every move on the list, and it lands", EveryMove);
            yield return ("maverick: no crawl", NoCrawl);
            yield return ("maverick: the rack", Rack);
            yield return ("maverick: bombs", Bombs);
            yield return ("maverick: glide", Glide);
            yield return ("maverick: altitude", Altitude);
            yield return ("maverick: Short Fuse", ShortFuse);
            yield return ("maverick: Backblast", Backblast);
            yield return ("maverick: Banking Run", Swoop);
            yield return ("maverick: Downdraft", Downdraft);
            yield return ("maverick: Pelican Dive", Dive);
            yield return ("maverick: throws", Throws);
            yield return ("maverick: Carpet Rollout", Carpet);
            yield return ("maverick: Warhead", Warhead);
            yield return ("maverick: CPUs play him", CpusPlay);
            yield return ("maverick: a CPU gets back to the stage with him", CpuReturns);
        }
    }
}
