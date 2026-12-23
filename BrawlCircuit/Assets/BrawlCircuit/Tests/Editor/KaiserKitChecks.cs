// =============================================================================
// KaiserKitChecks.cs - Kaiser's kit (data/characters/kaiser.json; Sim/Engine/Gadgets.cs): every listed move there with a clip
// key of its own, Recon Mode (the toggle and its armour, slower on his feet, the swapped specials), Marks (no damage of their
// own, harder hits after), the Breach Charge on floors, walls and people, K9 Takedown, the rappel hook, the Recon Drone's two
// levels and the Final Smash's cutscene. Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class KaiserKitChecks
    {
        static readonly string[] Moves =
        {
            "jab1", "jab2", "jab3", "dashAttack", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair",
            "nspecial", "nspecialRecon", "sspecial", "k9Drag", "sspecialRecon", "breachDetonate", "uspecial", "dspecial", "grab", "dashGrab", "pivotGrab", "pummel",
            "fthrow", "bthrow", "uthrow", "dthrow", "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack", "super1", "super2", "breaker", "breakerThrow",
            "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, bool supers = false, int players = 2, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "kaiser" });
            for (int i = 1; i < players; i++) cfg.players.Add(new PlayerConfig { charId = "darwin" });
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

        static void Drive(SimWorld w, int n, Func<int, InputFrame> p0, Action each = null)
        {
            var inp = new InputFrame[w.PlayerCount];
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                inp[0] = p0(k);
                w.Step(inp);
                each?.Invoke();
            }
        }

        static void Run(SimWorld w, int n, Action each = null) => Drive(w, n, k => InputFrame.Neutral, each);
        static void Press(SimWorld w, double lx, double ly, int b) => Drive(w, 1, k => I(lx, ly, b));

        public static string EveryMove()
        {
            var c = GameData.Character("kaiser");
            var anims = new HashSet<string>();
            foreach (var id in Moves)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            if (c.Move("rapidJab") != null) return "he has a rapid jab (his jabs should end on the bite)";
            if (c.Move("jab3").next != null) return "jab 3 goes on into something";
            foreach (var id in GameData.CharacterOrder)
                if (id != "kaiser" && GameData.Character(id).initialDash > c.initialDash) return id + "'s first dash is faster";
            return null;
        }

        public static string ReconToggle()
        {
            var w = World(80);
            var a = w.fighters[0];
            Press(w, 0, -1, Btn.Special);
            if (a.move != "dspecial") return "down special isn't the goggles (" + a.move + ")";
            Run(w, 40);
            if (!a.recon) return "his goggles didn't come down";
            {
                var t = World(11);
                var inp = new[] { I(0, -1, Btn.Special), I(0, 0, Btn.Attack) };
                t.Step(inp);
                Run(t, 40);
                if (t.fighters[0].percent <= 0) return "the armour test's jab missed";
                if (!t.fighters[0].recon) return "a jab stopped him flipping his goggles";
            }
            double Top(bool run)
            {
                double top = 0;
                a.x = -60; a.vx = 0;
                Drive(w, 40, k => I(run ? 1 : 0.6), () => top = Math.Max(top, a.vx));
                Run(w, 40);
                return top;
            }
            double rr = Top(true), rw = Top(false);
            Press(w, 0, 0, Btn.Special);
            if (a.move != "nspecialRecon") return "neutral special in recon isn't the laser (" + a.move + ")";
            Run(w, 50);
            Press(w, 0, -1, Btn.Special);
            Run(w, 40);
            if (a.recon) return "his goggles didn't go back up";
            double ar = Top(true), aw = Top(false);
            if (Math.Abs(rr / ar - 0.85) > 0.02) return $"his recon sprint is {rr / ar:0.00} of his sprint, not 0.85";
            if (rw >= aw) return "his recon walk isn't slower";
            Press(w, 0, 0, Btn.Special);
            return a.move == "nspecial" ? null : "neutral special in assault isn't the bark (" + a.move + ")";
        }

        static double Hit(bool marked, out double kb)
        {
            var w = World(12);
            var b = w.fighters[1];
            b.percent = 40;
            if (marked) w.Mark(0, b, 360);
            double k = 0;
            Press(w, 1, 0, Btn.Attack);
            Drive(w, 40, i => InputFrame.Neutral, () => { foreach (var e in w.events) if (e.type == "hit" && e.port == 1) k = e.kb; });
            kb = k;
            return b.percent - 40;
        }

        public static string LaserMarks()
        {
            var w = World(60);
            var b = w.fighters[1];
            w.fighters[0].recon = true;
            Press(w, 0, 0, Btn.Special);
            Run(w, 30);
            if (b.markTimer <= 0) return "the laser didn't Mark him";
            if (b.percent != 0) return "the laser did damage";
            if (b.state != FState.IDLE) return "the laser made him flinch (" + b.state + ")";
            double d0 = Hit(false, out double k0), d1 = Hit(true, out double k1);
            if (d0 <= 0) return "the forward smash / tilt test hit missed";
            if (d1 <= d0 * 1.1 || k1 <= k0 * 1.1) return $"a hit on a Marked fighter isn't harder ({d0} -> {d1}, kb {k0:0} -> {k1:0})";
            Run(w, 400);
            return b.markTimer == 0 ? null : "the Mark never wears off";
        }

        public static string BreachCharge()
        {
            // on the floor
            var w = World(140);
            var a = w.fighters[0];
            a.recon = true;
            Press(w, 1, 0, Btn.Special);
            if (a.move != "sspecialRecon") return "side special in recon isn't the charge (" + a.move + ")";
            Run(w, 70);
            var c = w.projectiles.Find(p => p.id == "breachCharge");
            if (c == null || !c.landed) return "the charge didn't stick to the floor";
            double at = c.x;
            Run(w, 200);
            if (c.dead || c.x != at) return "the charge didn't stay put";
            Press(w, 1, 0, Btn.Special);
            if (!w.projectiles.Exists(p => p.id == "breachBlast")) return "the second press didn't set it off";
            // on someone
            w = World(34);
            a = w.fighters[0];
            var b = w.fighters[1];
            a.recon = true;
            Press(w, 1, 0, Btn.Special);
            Run(w, 60);
            if (b.percent != 0) return "sticking it on someone hurt them";
            c = w.projectiles.Find(p => p.id == "breachStuck");
            if (c == null) return "the charge didn't stick to him";
            b.x += 20;
            Run(w, 2);
            if (Math.Abs(c.x - b.x) > 1) return "the charge didn't stay on him";
            a.x = -80;
            Press(w, 1, 0, Btn.Special);
            Run(w, 10);
            return b.percent > 10 ? null : "the charge on him did " + b.percent;
        }

        public static string Takedown()
        {
            foreach (bool shield in new[] { false, true })
            {
                var w = World(34);
                var a = w.fighters[0];
                var b = w.fighters[1];
                bool low = false;
                Press(w, 1, 0, Btn.Special);
                if (a.move != "sspecial") return "side special isn't K9 Takedown (" + a.move + ")";
                var inp = new InputFrame[2];
                for (int k = 0; k < 110; k++)
                {
                    inp[0] = InputFrame.Neutral;
                    inp[1] = shield ? I(0, 0, Btn.Shield) : InputFrame.Neutral;
                    w.Step(inp);
                    low |= a.move == "k9Drag" && b.state == FState.THROWN && b.y - a.y < 2;
                }
                if (!low) return "he didn't drag " + (shield ? "a shielding" : "a standing") + " rival to the floor";
                if (b.percent < 11) return "the takedown did " + b.percent;
            }
            return null;
        }

        public static string Rappel()
        {
            var w = World(140);
            var a = w.fighters[0];
            double top = 0;
            Press(w, 0, 1, Btn.Special);
            if (a.move != "uspecial") return "up special isn't the rappel line (" + a.move + ")";
            bool hook = false;
            Run(w, 60, () => { top = Math.Max(top, a.y); hook |= w.projectiles.Exists(p => p.id == "rappelHook"); });
            if (!hook) return "no hook out of the launcher";
            if (top < 35) return $"it only took him up {top:0}";
            // off the stage, under the ledge: it finds it
            w = World(-100);
            a = w.fighters[0];
            var L = w.Stage.ledges.OrderByDescending(l => l.x).First();
            a.grounded = false; a.groundId = -1; a.EnterState(FState.AIR);
            a.x = a.prevX = L.x + 34; a.y = a.prevY = L.y - 34; a.facing = -1;
            Press(w, 0, 1, Btn.Special);
            bool held = false;
            Run(w, 60, () => held |= a.ledgeId >= 0);
            if (!held) return "the hook didn't bring him to the ledge";
            // and it hits on the way
            w = World(20);
            a = w.fighters[0];
            var b = w.fighters[1];
            b.y = b.prevY = 30; b.grounded = false; b.groundId = -1; b.EnterState(FState.AIR);
            a.y = a.prevY = 4;
            Press(w, 0, 1, Btn.Special);
            Run(w, 30, () => { if (b.percent == 0) { b.y = 32; b.vy = 0; b.x = 26; } });
            return b.percent > 0 ? null : "the hook goes through people";
        }

        public static string Drone()
        {
            foreach (int level in new[] { 1, 2 })
            {
                var w = World(60, true, 3);
                var a = w.fighters[0];
                var b = w.fighters[1];
                a.surge = 100;
                Drive(w, 1, k => I(level == 2 ? 1 : 0, level == 1 ? -1 : 0, Btn.Amp));
                if (a.move != "super" + level) return $"SUPER {level} didn't start ({a.move})";
                if (Math.Abs(a.surge - (100 - level * SimWorld.SurgeBar)) > 0.01) return $"SUPER {level} cost {100 - a.surge}";
                for (int k = 0; k < 40 && a.droneLeft == 0; k++) Run(w, 1);
                if (a.droneLeft == 0) return "no drone";
                int up = 0;
                var shots = new List<int>();
                double lost = 0;
                bool all = true, stunned = false;
                while (a.droneLeft > 0 && up < 2000)
                {
                    double was = b.percent, wasC = w.fighters[2].percent;
                    Run(w, 1);
                    up++;
                    lost += b.percent - was + w.fighters[2].percent - wasC;
                    if (w.projectiles.Exists(p => p.id == "droneShot" && p.age <= 1)) shots.Add(up);
                    if (a.droneLeft > 0 && (b.markTimer <= 0 || w.fighters[2].markTimer <= 0)) all = false;
                    if (up == 100) a.recon = true; // (whatever mode he's in)
                    stunned |= b.state == FState.DIZZY || w.fighters[2].state == FState.DIZZY;
                }
                int want = level == 1 ? 480 : 720;
                if (Math.Abs(up - want) > 2) return $"the level {level} drone was up {up} frames, not {want}";
                if (!all) return "the drone let someone go unMarked";
                Run(w, 60, () => { });
                if (level == 1 && (shots.Count > 0 || lost > 0)) return "the level 1 drone attacks";
                if (level == 2)
                {
                    if (shots.Count != 3) return $"the level 2 drone fired {shots.Count} times ({string.Join(", ", shots)})";
                    if (Math.Abs(shots[1] - shots[0] - 240) > 2) return "its shots aren't 4 seconds apart";
                    if (!stunned) return "its shot doesn't stop anyone";
                    if (Math.Abs(b.percent + w.fighters[2].percent - 15) > 0.01) return $"three shots did {b.percent + w.fighters[2].percent}, not 5 each";
                    if (b.percent > 0 && Math.Abs(b.x - 60) > 6) return $"its shot pushed him to {b.x:0}";
                }
                if (b.markTimer > 0) return "still Marked after the drone left";
            }
            return null;
        }

        public static string FinalSmash()
        {
            var w = World(24, true);
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.surge = 100;
            Press(w, 0, 0, Btn.Amp);
            bool scene = false;
            for (int k = 0; k < 1500; k++)
            {
                Run(w, 1);
                scene |= w.breakerScene == "kaiser_breach";
                if (scene && w.breakerBy < 0) { Run(w, 60); break; }
            }
            if (!scene) return "Breach and Clear never cut to the body cam (" + a.move + ")";
            if (a.surge > 1) return "it didn't spend the whole meter";
            return b.percent > 25 ? null : "Breach and Clear did " + b.percent;
        }

        public static string CrawlsUnder()
        {
            var w = World(120);
            var a = w.fighters[0];
            double x = a.x;
            Drive(w, 30, k => I(k < 5 ? 0 : 0.6, -0.9));
            if (a.x - x < 4) return "he doesn't crawl";
            double top = Combat.GetHurtboxes(a, GameData.Character("kaiser")).Max(c => Math.Max(c.ay, c.by) + c.r) - a.y;
            return top < 13 ? null : $"crawling he's still {top:0.0} high";
        }

        public static string FlashbangBursts()
        {
            var w = World(3);
            var b = w.fighters[1];
            b.x = 0; b.y = 46; b.grounded = false; b.groundId = -1; b.EnterState(FState.AIR);
            Press(w, 0, 1, Btn.Attack);
            bool blast = false;
            // (an up tilt from a soft tilt; the smash is a flick, so ask for it directly)
            w.fighters[0].EnterState(FState.ATTACK, "usmash");
            Run(w, 45, () => { blast |= w.projectiles.Exists(p => p.id == "flashBurst"); if (b.percent == 0) { b.y = 46; b.vy = 0; b.x = w.fighters[0].x; } });
            if (!blast) return "the flashbang never went off";
            return b.percent >= 14 ? null : "the flashbang did " + b.percent + " to a jumper";
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("kaiser: every listed move, each with a clip of its own; the fastest first dash", EveryMove);
            yield return ("kaiser: the goggles: armour, recon on and off, 15% slower, his specials swapped", ReconToggle);
            yield return ("kaiser: the laser Marks without hurting; a Marked fighter takes more damage and knockback", LaserMarks);
            yield return ("kaiser: the breach charge sticks to floor and fighter, and goes off on the second press", BreachCharge);
            yield return ("kaiser: K9 Takedown drags them to the floor, shield or not", Takedown);
            yield return ("kaiser: the rappel line: up, onto the ledge, and the hook hits", Rappel);
            yield return ("kaiser: the drone: 8 s and 12 s, everyone Marked, three stunning shots of exactly 5", Drone);
            yield return ("kaiser: Breach and Clear cuts to its cutscene", FinalSmash);
            yield return ("kaiser: his belly crawl is low", CrawlsUnder);
            yield return ("kaiser: his up smash's flashbang bursts overhead", FlashbangBursts);
        }
    }
}
