// =============================================================================
// ScourgeKitChecks.cs - Scourge's kit (data/characters/scourge.json; Sim/Engine/Scourge.cs): every listed move there, Home and Away;
// the anchor leaving him, lodging, reeled in, hauling him to it, coming home by itself; what he's like without it; his down
// special's armour and parry; the drop, the ledge, the healing and the ink. Each returns null on success or a failure message
// (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class ScourgeKitChecks
    {
        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("scourge: every move, Home and Away", EveryMove);
            yield return ("scourge: the cannon shot, charged and not", Cannon);
            yield return ("scourge: reeling it in", ReelIn);
            yield return ("scourge: hauling himself to it", Haul);
            yield return ("scourge: lighter without it", Lighter);
            yield return ("scourge: the anchor's never lost", NeverLost);
            yield return ("scourge: planting it", Plant);
            yield return ("scourge: the parry", Parry);
            yield return ("scourge: dropping it", Drop);
            yield return ("scourge: slung overhead", Overhead);
            yield return ("scourge: letting go of the swing", Smash);
            yield return ("scourge: healing", Regen);
            yield return ("scourge: the ink", InkThrow);
            yield return ("scourge: the Kraken's tentacles", KrakenSlaps);
            yield return ("scourge: the Kraken's sea", KrakenSea);
            yield return ("scourge: Keelhaul", Keelhaul);
            yield return ("scourge: a reset ends the Kraken", KrakenReset);
        }

        static readonly string[] Moves =
        {
            "jab1", "jab2", "jab1Away", "jab2Away", "jab3Away", "jabRapidAway", "dashAttack", "dashAttackAway", "ftilt", "utilt", "dtilt", "fsmash", "fsmashAway", "usmash", "usmashAway",
            "dsmash", "dsmashAway", "nair", "nairAway", "fair", "fairAway", "bair", "uair", "uairAway", "dair", "dairAway", "nspecial", "nspecialAway", "sspecial", "sspecialAway",
            "uspecial", "uspecialAway", "dspecial", "dspecialAway", "grab", "dashGrab", "pivotGrab", "pummel", "pummelAway", "fthrow", "bthrow", "uthrow", "dthrow", "getupAttack",
            "getupAttackDown", "getupAttackTrip", "ledgeAttack", "super1", "super2", "breaker", "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, string stage = "finalline", string foe = "darwin")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true };
            cfg.players.Add(new PlayerConfig { charId = "scourge" });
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
        static void Press(SimWorld w, double lx, double ly, int b) => Drive(w, 1, k => I(lx, ly, b));
        static bool Saw(SimWorld w, string type) => w.events.Any(e => e.type == type);
        static void Air(Fighter f, double y) { f.y = f.prevY = y; f.grounded = false; f.groundId = -1; f.EnterState(FState.AIR); }

        // Away, with the anchor lodged `far` in front of him and nobody near.
        static SimWorld Gone(out Projectile p, double gap = -120)
        {
            var w = World(gap);
            Press(w, 1, 0, Btn.Special);
            Run(w, 110);
            p = w.AnchorOf(w.fighters[0]);
            return w;
        }

        public static string EveryMove()
        {
            var c = GameData.Character("scourge");
            foreach (var id in Moves) if (c.Move(id) == null) return "no " + id;
            if (c.Move("jab3") != null) return "he has a jab 3 at Home";
            foreach (var kv in c.gearMoves) foreach (var (_, to) in kv.Value) if (c.Move(to) == null) return kv.Key + " swaps to " + to + ", which isn't there";
            var w = Gone(out var p);
            if (p == null) return "the side special never left the anchor out";
            w.fighters[1].x = w.fighters[1].prevX = w.fighters[0].x + 11;
            bool rapid = false, finish = false;
            Drive(w, 180, k => I(0, 0, k < 110 && k % 4 < 2 ? Btn.Attack : 0), () =>
            {
                rapid |= w.fighters[0].move == "jabRapidAway";
                foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && e.move == "jabRapidAway" && e.dmg > 3) finish = true;
            });
            return !rapid ? "Away, mashing jab never reaches the rapid jab" : !finish ? "the rapid jab's uppercut never lands" : null;
        }

        static double Shot(int hold, out SimWorld w)
        {
            w = World(-150);
            var f = w.fighters[0];
            f.x = f.prevX = -60;
            Drive(w, 160, k => I(0, 0, k <= hold ? Btn.Special : 0));
            var p = w.AnchorOf(f);
            return p != null && p.anchorMode == SimWorld.Lodged ? p.x - f.x : -1;
        }

        public static string Cannon()
        {
            double tap = Shot(0, out var w), full = Shot(80, out _);
            if (tap < 0) return "a missed shot isn't lying on the floor";
            if (!w.fighters[0].anchorOut) return "he isn't Away with it lying there";
            if (full < tap + 20) return $"charging doesn't carry it further ({tap:0} against {full:0})";
            var h = World(40);
            bool hit = false;
            Drive(h, 140, k => I(0, 0, k == 0 ? Btn.Special : 0), () => hit |= h.events.Any(e => e.type == "hit" && e.port == 1 && e.move == "proj:anchorShot"));
            if (!hit) return "it misses someone standing 40 in front of him";
            return h.fighters[0].anchorOut ? "it hit, and he's still Away" : null;
        }

        // How long it takes to come home, and what it does to someone stood between.
        static int ReelTime(bool held, out SimWorld w, bool foe = false)
        {
            w = Gone(out var p);
            if (p == null) return -1;
            var f = w.fighters[0];
            if (foe) { w.fighters[1].x = w.fighters[1].prevX = (f.x + p.x) / 2; w.fighters[1].y = w.fighters[1].prevY = f.y; }
            var ww = w;
            for (int k = 0; k < 200; k++)
            {
                Drive(ww, 1, _ => I(0, 0, k == 0 || held ? Btn.Special : 0));
                if (!f.anchorOut) return k;
            }
            return -1;
        }

        public static string ReelIn()
        {
            int tap = ReelTime(false, out _), held = ReelTime(true, out _);
            if (tap < 0 || held < 0) return "it never comes home";
            if (held >= tap - 4) return $"holding it isn't quicker ({held} against {tap} frames)";
            ReelTime(false, out var w, true);
            var v = w.fighters[1];
            if (v.stats.damageTaken < 5.9 || v.stats.damageTaken > 7.7) return $"on its way home it does {v.stats.damageTaken} (6, x1.2 one on one, x1.05 fresh)";
            double x0 = v.x;
            return v.x > w.fighters[0].x + 45 ? $"it knocked them away from him (to {x0:0})" : null;
        }

        public static string Haul()
        {
            var w = Gone(out var p);
            if (p == null) return "the anchor isn't out";
            var f = w.fighters[0];
            double to = p.x, d0 = to - f.x;
            var v = w.fighters[1];
            v.x = v.prevX = f.x + d0 * 0.6; v.y = v.prevY = f.y;
            bool hit = false;
            int home = -1;
            Drive(w, 70, k => I(k < 2 ? 1 : 0, 0, k == 0 ? Btn.Special : 0), () =>
            {
                hit |= w.events.Any(e => e.type == "hit" && e.port == 1 && e.move == "sspecialAway");
                if (home < 0 && !f.anchorOut) home = w.frame;
            });
            if (home < 0) return "he never got to it";
            if (Math.Abs(f.x - to) > 30) return $"he ended {Math.Abs(f.x - to):0} from where it was";
            return !hit ? "he went through someone in his way without hitting them" : null;
        }

        public static string Lighter()
        {
            var w = Gone(out _);
            var f = w.fighters[0];
            var def = GameData.Character("scourge");
            if (SimWorld.Weight(f, def) >= def.weight) return "he's no lighter Away";
            double Top(SimWorld s) { var g = s.fighters[0]; double t = 0; Drive(s, 24, k => I(1, 0), () => t = Math.Max(t, Math.Abs(g.vx))); return t; }
            double away = Top(w), home = Top(World(-150));
            if (away < home * 1.1) return $"he runs no quicker Away ({away:0.00} against {home:0.00})";
            double Crawl(SimWorld s) { var g = s.fighters[0]; Drive(s, 20, k => I(0, -1)); double x = g.x; Drive(s, 20, k => I(0.6, -0.75)); return Math.Abs(g.x - x); }
            if (Crawl(Gone(out _)) < 4) return "he can't crawl Away";
            return Crawl(World(-150)) > 1 ? "he crawls at Home, with an anchor in his hand" : null;
        }

        // Leaving it behind, and falling off with it: it always comes back.
        public static string NeverLost()
        {
            var w = Gone(out var p);
            var f = w.fighters[0];
            f.x = f.prevX = p.x - 130;
            Run(w, 140);
            if (f.anchorOut) return "left behind past the end of its chain, it never came home";
            foreach (var stage in GameData.Stages.Keys.ToList())
            {
                var s = World(-60, stage);
                var g = s.fighters[0];
                var fl = s.Stage.surfaces[0];
                g.x = g.prevX = fl.x2 - 6; g.y = g.prevY = fl.YAt(fl.x2 - 6); g.facing = 1;
                Press(s, 1, 0, Btn.Special);
                for (int k = 0; k < 400 && !(k > 60 && !g.anchorOut); k++)
                {
                    Drive(s, 1, _ => I(0, 0, k == 150 ? Btn.Special : 0));
                    if (double.IsNaN(g.x)) return "he's nowhere on " + stage;
                }
                if (g.anchorOut) return "thrown off the edge of " + stage + ", it never came home";
            }
            var ko = Gone(out _);
            ko.fighters[0].y = ko.fighters[0].prevY = ko.Stage.blast.bottom - 50;
            ko.fighters[0].grounded = false;
            Run(ko, 5);
            Run(ko, 200);
            return ko.fighters[0].anchorOut || ko.AnchorOf(ko.fighters[0]) != null ? "KO'd with it out, he came back without it" : null;
        }

        // The foe's attack (its impact on frame `lands`) reaching him 10 frames into planting it: is he still doing it?
        static bool Holds(double lx, int lands, out double took)
        {
            var w = World(-13);
            var f = w.fighters[0];
            w.fighters[1].facing = 1;
            const int at = 40, go = at - 10;
            double t = 0;
            bool held = false;
            Drive(w, at + 6, k => I(0, k == go ? -1 : 0, k == go ? Btn.Special : 0), () => { t = Math.Max(t, f.percent); held = f.state == FState.SPECIAL && f.move == "dspecial"; },
                  k => k >= at - lands - 1 && k < at - lands + 1 && k == at - lands ? I(lx, 0, Btn.Attack) : InputFrame.Neutral);
            took = t;
            return held;
        }

        public static string Plant()
        {
            var foe = GameData.Character("darwin");
            bool light = Holds(0, foe.Move("jab1").hitboxes[0].start, out double small), heavy = Holds(1, (foe.Move("fsmash").hitboxes[0].start), out double big);
            if (small <= 0 || small > 12) return $"the jab did {small}, not a hit of up to 12";
            if (big <= 12) return $"the smash did {big}, not a hit over 12";
            if (!light) return $"a hit of {small} stopped him planting it";
            if (heavy) return $"a hit of {big} didn't stop him";
            var w = World(9);
            bool hit = false;
            Drive(w, 70, k => I(0, k == 0 ? -1 : 0, k == 0 ? Btn.Special : 0), () => hit |= w.events.Any(e => e.type == "hit" && e.port == 1 && e.move == "dspecial"));
            var p = w.AnchorOf(w.fighters[0]);
            if (p == null || p.anchorMode != SimWorld.Lodged) return "it isn't left standing in the floor";
            return hit ? null : "it doesn't hurt who's next to him";
        }

        public static string Parry()
        {
            var w = Gone(out var p);
            var f = w.fighters[0];
            var v = w.fighters[1];
            v.x = v.prevX = f.x + 12; v.y = v.prevY = f.y; v.facing = -1;
            bool parried = false;
            Drive(w, 90, k => I(0, k == 2 ? -1 : 0, k == 2 ? Btn.Special : 0), () => parried |= Saw(w, "counter"), k => I(0, 0, k == 8 ? Btn.Attack : 0));
            if (!parried) return "a jab into it isn't caught";
            if (f.percent > 0) return "he was hurt through it";
            if (v.stats.damageTaken < 10) return $"the anchor did {v.stats.damageTaken} coming back through them";
            return f.anchorOut ? "it isn't back in his hand" : null;
        }

        public static string Drop()
        {
            // low: it reaches the floor first
            var w = World(-120);
            Air(w.fighters[0], w.fighters[0].y + 12);
            Drive(w, 60, k => I(0, k == 0 ? -1 : 0, k == 0 ? Btn.Attack : 0));
            if (!w.fighters[0].anchorOut) return "dropped onto the floor, it isn't lying there";
            // high: the chain goes tight and takes him down with it
            var h = World(-120);
            var f = h.fighters[0];
            Air(f, f.y + 90);
            bool taut = false;
            double fastest = 0;
            Drive(h, 90, k => I(0, k == 0 ? -1 : 0, k == 0 ? Btn.Attack : 0), () => { taut |= Saw(h, "chainTaut"); fastest = Math.Min(fastest, f.vy); });
            if (!taut) return "the chain never went tight";
            if (fastest > -GameData.Character("scourge").fastFall) return $"it drags him down no quicker than a fast fall ({fastest:0.0})";
            return f.anchorOut ? "he landed with it and he's still Away" : null;
        }

        public static string Overhead()
        {
            var w = World(-120);
            var f = w.fighters[0];
            Air(f, f.y + 40);
            bool was = false;
            Drive(w, 60, k => I(0, k == 0 ? 1 : 0, k == 0 ? Btn.Attack : 0), () => was |= f.anchorOut);
            if (!was || f.anchorOut) return "up air: the anchor doesn't go up and come back";
            // the ledge
            var s = World(-150);
            var g = s.fighters[0];
            var L = s.Stage.ledges.OrderByDescending(l => l.x).First();
            g.x = g.prevX = L.x + 20;
            Air(g, L.y - 45);
            bool hung = false;
            Drive(s, 80, k => I(0, k == 0 ? 1 : 0, k == 0 ? Btn.Special : 0), () => hung |= g.ledgeId >= 0);
            if (!hung) return "up special: it doesn't bring him up to a ledge 45 above";
            // somebody overhead
            var o = World(0);
            var v = o.fighters[1];
            Air(v, o.fighters[0].y + 48);
            v.vy = 1.2;
            bool pull = false;
            Drive(o, 60, k => I(0, k == 0 ? 1 : 0, k == 0 ? Btn.Special : 0), () => pull |= o.fighters[0].move == "uspecialPull");
            return pull ? null : "up special: it doesn't bring him up to someone it hits";
        }

        public static string Smash()
        {
            var w = World(-150);
            var f = w.fighters[0];
            Drive(w, 100, k => I(k == 0 ? 1 : 0, 0, k == 0 ? Btn.Attack : 0));
            var p = w.AnchorOf(f);
            if (p == null) return "he doesn't let go of it at the end of the swing";
            return p.anchorMode != SimWorld.Lodged ? "it isn't lying on the floor" : p.x < f.x + 14 || p.x > f.x + 60 ? $"it's {p.x - f.x:0} away: a short distance forward" : null;
        }

        public static string Regen()
        {
            var w = World(-150);
            var f = w.fighters[0];
            var v = w.fighters[1];
            f.percent = 40; f.unhit = 0;
            Run(w, 590);
            if (f.percent < 40) return "he heals before the 10 seconds are up";
            Run(w, 310);
            if (f.percent > 36 || f.percent < 34) return $"5 seconds of it took him from 40 to {f.percent}";
            double at = f.percent;
            v.x = v.prevX = f.x + 11; v.y = v.prevY = f.y; v.facing = -1;
            Drive(w, 20, k => InputFrame.Neutral, null, k => I(0, 0, k == 0 ? Btn.Attack : 0));
            if (f.percent <= at) return "the jab meant to stop it missed";
            at = f.percent;
            Run(w, 300);
            return f.percent < at ? "a hit doesn't stop it" : null;
        }

        public static string InkThrow()
        {
            var w = World(11);
            var v = w.fighters[1];
            Drive(w, 150, k => I(0, k > 24 && k < 30 ? -1 : 0, k == 0 ? Btn.Grab : 0));
            if (v.inkSlow <= 0) return "the down throw leaves nobody inky";
            if (v.inkSlow > 420) return "it lasts longer than 7 seconds";
            var d = GameData.Character(v.charId);
            double p = SimWorld.Pace(v, d, m => m.run);
            return Math.Abs(p - 0.85) > 1e-9 ? $"inky, they move at {p:0.00} of their speed" : null;
        }

        // The Kraken up, its sea risen, the foe at x (a fraction along the floor) this far off it.
        static SimWorld Risen(double u, double up, double percent)
        {
            var w = World(-30);
            w.fighters[0].EnterState(FState.SPECIAL, "breaker");
            Run(w, 70 + SimWorld.KRAKEN_RISE + 4);
            var (x1, x2, top) = w.SolidFloor();
            var v = w.fighters[1];
            v.percent = percent;
            v.x = v.prevX = x1 + (x2 - x1) * u;
            v.vx = v.vy = 0;
            if (up == 0) { v.y = v.prevY = top; } else Air(v, top + up);
            return w;
        }

        public static string KrakenSlaps()
        {
            var w = Risen(0.2, 0, 0);
            if (w.krakenBy != 0) return "nothing came up";
            double Hit(double u, double lx, double ly) { var s = Risen(u, 0, 0); Drive(s, 60, k => I(lx, ly)); return s.fighters[1].stats.damageTaken; }
            if (Hit(0.2, -1, 0) <= 0 || Hit(0.8, 1, 0) <= 0 || Hit(0.5, 0, 1) <= 0 || Hit(0.5, 0, -1) <= 0) return "a tentacle misses someone standing where it lands";
            if (Hit(0.8, -1, 0) > 0 || Hit(0.2, 1, 0) > 0 || Hit(0.1, 0, 1) > 0) return "a tentacle hits someone on another side";
            int reach = 0;
            Drive(w, 100, k => I(k % 2 == 0 ? 1 : -1, 0), () => reach += w.events.Count(e => e.type == "krakenReach"));
            if (reach > 3) return $"{reach} slaps in 100 frames: more than one at once";
            Run(w, 800);
            if (w.krakenBy >= 0) return "it never ends";
            Run(w, 60);
            var f = w.fighters[0];
            return !f.IsActive || !f.grounded || f.blackout > 0 || f.percent > 0 ? $"he isn't back on the stage ({f.state} at {f.x:0}, {f.y:0})" : null;
        }

        public static string KrakenSea()
        {
            // how many presses it takes to get out (one every other frame), -1 never
            int Presses(double percent)
            {
                var w = Risen(-0.12, 4, percent);
                var v = w.fighters[1];
                int n = 0;
                bool caught = false;
                for (int k = 0; k < 260; k++)
                {
                    bool press = caught && k % 2 == 0;
                    Drive(w, 1, _ => InputFrame.Neutral, null, _ => I(0, 0, press ? Btn.Jump : 0));
                    if (v.seaHold > 0) caught = true;
                    if (press) n++;
                    if (caught && v.seaHold == 0) return v.IsActive && v.state != FState.KO ? n : -1;
                }
                return caught ? -1 : -2;
            }
            int low = Presses(0), high = Presses(100), gone = Presses(165);
            if (low == -2) return "someone falling into it isn't caught";
            if (low < 0 || high < 0) return "nobody ever gets out of it";
            if (high <= low + 4) return $"it's no harder at 100% ({high} presses against {low})";
            return gone != -1 ? $"at 165% it lets them go after {gone} presses" : null;
        }

        // KEELHAUL catches (home or away) and goes all the way through: the drags, over his head, the launch.
        public static string Keelhaul()
        {
            foreach (bool away in new[] { false, true })
            {
                var w = World(18);
                var a = w.fighters[0]; var b = w.fighters[1];
                if (away) a.anchorOut = true;
                a.EnterState(FState.SPECIAL, "super2");
                bool threw = false, launched = false;
                Run(w, 220, () => { threw |= a.move == "keelhaul"; launched |= w.events.Any(e => e.type == "hit" && e.move == "keelhaul" && !e.pummel); });
                if (!threw) return $"super2 (away: {away}) didn't catch";
                if (!launched || b.percent < 20) return $"Keelhaul (away: {away}) did {b.percent}, launched: {launched}";
                if (a.grabPartner >= 0 || b.grabPartner >= 0) return "still holding on afterwards";
            }
            return null;
        }

        public static string KrakenReset()
        {
            var w = World();
            w.fighters[0].EnterState(FState.SPECIAL, "breaker");
            Run(w, 120);
            if (w.krakenBy < 0) return "no Kraken to begin with";
            w.ResetTraining();
            return w.krakenBy >= 0 || w.krakenLeft > 0 || w.fighters.Any(f => f.seaHold > 0) ? "the Kraken's still out after a reset" : null;
        }
    }
}
