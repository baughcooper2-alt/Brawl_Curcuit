// =============================================================================
// KokoKitChecks.cs - Koko's kit (data/characters/duddud.json, docs/koko-moveset-2026-12-23-stances.md): the Arm Stance / Hand Stance
// swap, his heavy shot and his quick volley (walking while he fires), the rapid jab out of his jab 2, his two whole movesets,
// and his supers and Arsenal Overdrive set up. Each returns null on success or a failure
// message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class KokoKitChecks
    {
        static SimWorld World()
        {
            var cfg = new WorldConfig { stageId = "finalline", seed = 1, stocks = 3, skipCountdown = true };
            cfg.players.Add(new PlayerConfig { charId = "duddud" });
            cfg.players.Add(new PlayerConfig { charId = "darwin" });
            return SimWorld.Create(cfg);
        }

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        static void Drive(SimWorld w, int n, Func<int, InputFrame> p0)
        {
            var inp = new InputFrame[w.PlayerCount];
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                inp[0] = p0(k);
                w.Step(inp);
            }
        }

        static void Run(SimWorld w, int n) => Drive(w, n, k => InputFrame.Neutral);

        static void Place(Fighter f, double x) { f.x = f.prevX = x; f.vx = f.vy = 0; }

        static void Swap(SimWorld w) { Drive(w, 1, k => I(0, -1, Btn.Special)); Run(w, 45); }

        // Down special swaps his stance, both ways, on the ground and in the air; his moves follow it; a KO puts the blasters back on the backpack.
        public static string StanceSwap()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            Drive(w, 1, k => I(0, -1, Btn.Special));
            if (a.move != "dspecial") return "down special isn't the swap (" + a.move + ")";
            if (a.recon) return "the blasters changed hands on the first frame, not at the hand-off";
            Run(w, 45);
            if (!a.recon) return "the swap didn't put the blasters in his hands";
            foreach (var (name, x, y, b) in new[] { ("nspecialH", 0.0, 0.0, Btn.Special), ("jab1H", 0.0, 0.0, Btn.Attack), ("grabH", 0.0, 0.0, Btn.Grab), ("dspecialH", 0.0, -1.0, Btn.Special) })
            {
                Drive(w, 1, k => I(x, y, b));
                if (a.move != name) return "in the Hand Stance he did " + a.move + ", not " + name;
                Run(w, 80);
            }
            if (a.recon) return "the second swap didn't put them back";
            Drive(w, 1, k => I(0, 0, Btn.Jump)); // and in the air
            Run(w, 14);
            Swap(w);
            if (!a.recon) return "he can't swap in the air";
            int stocks = a.stocks;
            Drive(w, 1, k => I(0, 0, Btn.Jump));
            Run(w, 10);
            a.y = -400;
            for (int k = 0; k < 400 && !(a.state == FState.IDLE && a.recon == false); k++) Run(w, 1);
            if (a.stocks >= stocks) return "the KO test never knocked him out";
            return a.recon ? "he came back from a KO still in the Hand Stance" : null;
        }

        // Down special just after landing a hit: the rest of the attack is dropped for the Swap Blast, which changes his stance and hits.
        // Not without a hit, and not twice running.
        public static string SwapBlast()
        {
            foreach (bool hands in new[] { false, true })
            {
                var w = World();
                var a = w.fighters[0];
                var r = w.fighters[1];
                Run(w, 30);
                if (hands) Swap(w);
                string tilt = hands ? "ftiltH" : "ftilt", blast = hands ? "swapBlastH" : "swapBlast";
                Place(r, a.x + a.facing * 8);
                double p0 = r.percent;
                Drive(w, 1, k => I(0.6 * a.facing, 0, Btn.Attack));
                if (a.move != tilt) return "the tilt was " + a.move;
                for (int i = 0; i < 40 && r.percent <= p0; i++) Run(w, 1);
                if (r.percent <= p0) return tilt + " missed";
                for (int i = 0; i < 20 && a.hitlag > 0; i++) Run(w, 1);
                double p1 = r.percent;
                Drive(w, 1, k => I(0, -1, Btn.Special));
                Run(w, 1);
                if (a.move != blast) return $"down special after {tilt} landed was {a.state} {a.move}, not {blast}";
                Run(w, 30);
                if (a.recon == hands) return blast + " didn't change his stance";
                if (r.percent <= p1) return blast + " didn't hit";
                Run(w, 40);
                Drive(w, 1, k => I(0, -1, Btn.Special));
                if (a.move != null && a.move.StartsWith("swapBlast")) return "a Swap Blast with no hit behind it";
            }
            return null;
        }

        // Each shot of his hands that lands loads the cannon; full, the arms' next shot is bigger and harder, once.
        public static string CannonLoad()
        {
            var w = World();
            var a = w.fighters[0];
            var def = GameData.Character("duddud");
            Run(w, 30);
            for (int i = 0; i < def.overcharge.load - 1; i++) w.LoadCannon(a, def, "quickBolt");
            if (a.overcharge > 0 || a.cannonLoad != def.overcharge.load - 1) return "loaded too soon: " + a.cannonLoad;
            w.LoadCannon(a, def, "heavyBolt");
            if (a.overcharge > 0) return "the big gun loaded itself";
            w.LoadCannon(a, def, "quickBolt");
            if (a.overcharge != def.overcharge.shots) return "full, but not overcharged";
            double Shot()
            {
                Drive(w, 1, k => I(0, 0, Btn.Special));
                for (int i = 0; i < 40; i++)
                {
                    Run(w, 1);
                    foreach (var p in w.projectiles) if (p.id == "heavyBolt" && !p.dead) { double k = p.power; Run(w, 90); return k; }
                }
                return -1;
            }
            double big = Shot(), plain = Shot();
            if (big < 1.5) return "the full cannon's shot is only x" + big;
            if (plain > 1.01) return "the shot after it is still overcharged: x" + plain;
            var v = World(); // and the real thing: quick fire landing loads it
            var b = v.fighters[0];
            Run(v, 30);
            Swap(v);
            Place(v.fighters[1], b.x + b.facing * 30);
            Drive(v, 1, k => I(0, 0, Btn.Special));
            Run(v, 60);
            return b.cannonLoad > 0 || b.overcharge > 0 ? null : "his quick fire landed and loaded nothing";
        }

        // The two stances told apart in numbers: every tilt, smash and back air.
        public static string StancesApart()
        {
            var def = GameData.Character("duddud");
            (int start, double reach, double power) Of(string m)
            {
                int start = 999; double reach = 0, power = 0;
                foreach (var h in def.Move(m).hitboxes)
                {
                    start = Math.Min(start, h.start);
                    reach = Math.Max(reach, Math.Max(Math.Abs(h.x), m.StartsWith("u") ? h.y : 0) + h.r);
                    power = Math.Max(power, h.dmg * h.kbg);
                }
                return (start, reach, power);
            }
            foreach (var m in new[] { "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair" })
            {
                var arms = Of(m); var hands = Of(m + "H");
                if (hands.start >= arms.start) return $"{m}: hands f{hands.start}, arms f{arms.start}";
                if (hands.power >= arms.power) return $"{m}: the hands hit as hard as the arms";
                if (m.EndsWith("tilt") && arms.reach < hands.reach + 1.5) return $"{m}: the arms reach {arms.reach:0.0}, his fists {hands.reach:0.0}";
            }
            return null;
        }

        // Neutral special: one slow heavy shot from the backpack's arms, or a quick stream of light ones from his hands.
        public static string HeavyOrQuick()
        {
            int Shots(bool hands, string id, out double kb)
            {
                var w = World();
                var a = w.fighters[0];
                Run(w, 30);
                if (hands) Swap(w);
                int n = 0;
                kb = GameData.Character("duddud").projectiles[id].hitbox.bkb;
                for (int k = 0; k < 60; k++)
                {
                    Drive(w, 1, j => I(0, 0, Btn.Special));
                    foreach (var e in w.events) if (e.type == "projectile" && e.id == id) n++;
                }
                return n;
            }
            int slow = Shots(false, "heavyBolt", out double heavy), quick = Shots(true, "quickBolt", out double light);
            if (slow < 1 || slow > 2) return "the heavy shot fired " + slow + " times in a second";
            if (quick < 8) return "the volley fired only " + quick + " in a second";
            return heavy > light * 2 ? null : "the heavy shot doesn't hit harder than the quick ones";
        }

        // Every Hand Stance move his rules name is there, and what it reaches with is further for a grab than his own arms'.
        public static string HandMoves()
        {
            var d = GameData.Character("duddud");
            foreach (var kv in d.gearMoves) foreach (var (_, mv) in kv.Value) if (d.Move(mv) == null || d.Move(kv.Key) == null) return "no move " + mv;
            double Reach(string m) { double r = 0; foreach (var h in d.Move(m).hitboxes) r = Math.Max(r, h.x + h.r); return r; }
            if (Reach("grabH") <= Reach("grab")) return "the metal claws don't grab further than his hands";
            foreach (var s in new[] { "nspecial", "sspecial", "uspecial", "dspecial" })
                if (Meter.AmpOf(d, s) != s + "Amp" || Meter.AmpOf(d, s + "H") != s + "Amp") return "his " + s + " can't be amplified in both stances";
            return Reach("jab1H") < Reach("sspecial") ? null : "his hands reach as far as the metal arms";
        }

        // Jab, jab, then Attack held: the rapid jab.
        public static string RapidJabOutOfJab2()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            Drive(w, 1, k => I(0, 0, Btn.Attack));
            Run(w, 8);
            if (a.move != "jab1") return "no jab 1 (" + a.move + ")";
            Drive(w, 1, k => I(0, 0, Btn.Attack));
            for (int k = 0; k < 30 && a.move != "rapidJab"; k++) Drive(w, 1, j => I(0, 0, Btn.Attack));
            if (a.move != "rapidJab") return "holding Attack after jab 2 didn't go into the rapid jab (" + a.move + ")";
            return null;
        }

        // The Arm Stance's down tilt hooks an ankle: whoever it hits comes toward him, not away.
        public static string AnkleHookPulls()
        {
            var w = World();
            var a = w.fighters[0];
            var v = w.fighters[1];
            Run(w, 30);
            Place(v, a.x + a.facing * 11);
            double x0 = v.x;
            Drive(w, 8, k => I(0, -1, 0)); // (crouched first: a down tilt, not a smash)
            Drive(w, 1, k => I(0, -1, Btn.Attack));
            if (a.move != "dtilt") return "down + Attack isn't his down tilt (" + a.move + ")";
            Run(w, 34);
            if (v.percent <= 0) return "the ankle hook missed";
            return (x0 - v.x) * a.facing > 1 ? null : $"the ankle hook didn't pull ({x0:0.0} to {v.x:0.0})";
        }

        // Every move of his two sets that he does differently now lands on someone standing where it reaches.
        public static string BothSetsLand()
        {
            foreach (var (move, dx, dy) in new[] {
                ("jab3", 8.0, 0.0), ("dashAttack", 14, 0), ("utilt", 1, 10), ("dtilt", 9, 0), ("usmash", 1, 12), ("dsmash", 7, 0), ("dsmash", -7, 0), ("nair", 6, 0), ("fair", 9, 0), ("bair", -10, 2), ("uair", 1, 12), ("dair", 0, -14),
                ("ftiltH", 12, 0), ("utiltH", 3, 6), ("nairH", 5, 0), ("fairH", 9, 0), ("bairH", -7, 0), ("usmashH", 0, 11), ("dsmashH", 8, 0), ("dsmashH", -8, 0) })
            {
                var w = World();
                var a = w.fighters[0];
                var v = w.fighters[1];
                Run(w, 30);
                bool air = GameData.Character("duddud").Move(move).kind == "air";
                if (move.EndsWith("H")) Swap(w);
                if (air) { a.y = a.prevY = 40; a.grounded = false; a.groundId = -1; a.vy = 0; }
                a.EnterState(air ? FState.AIR_ATTACK : FState.ATTACK, move, true);
                double hurt = v.percent;
                for (int k = 0; k < 40 && v.percent <= hurt; k++)
                {
                    Place(v, a.x + a.facing * dx);
                    v.y = v.prevY = Math.Max(a.y + dy, 0);
                    if (v.y > 0.5) { v.grounded = false; v.groundId = -1; }
                    Run(w, 1);
                }
                if (v.percent <= hurt) return $"{move} missed someone at ({dx}, {dy})";
            }
            return null;
        }

        // The Arm Stance's down air is a pogo stick: he springs up off a person and off the floor.
        public static string PogoBounces()
        {
            foreach (bool person in new[] { true, false })
            {
                var w = World();
                var a = w.fighters[0];
                var v = w.fighters[1];
                Run(w, 30);
                if (!person) Place(v, a.x + 60);
                a.y = a.prevY = person ? 26 : 14; a.grounded = false; a.groundId = -1; a.vx = a.vy = 0;
                a.EnterState(FState.AIR_ATTACK, "dair", true);
                bool up = false;
                double low = a.y;
                for (int k = 0; k < 60 && !up; k++) { if (person) Place(v, a.x); Run(w, 1); low = Math.Min(low, a.y); up = a.vy > 1 && a.y > low + 1; }
                if (!up) return person ? "the pogo didn't bounce off a person (" + a.move + ", " + v.percent + "%)" : "the pogo didn't bounce off the floor (" + a.state + ")";
                if (person && a.move != "pogoHop") return "bounced off a person into " + a.move;
            }
            return null;
        }

        // The kick of both blasters behind him pushes him forward.
        public static string KickbackPushes()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            Place(w.fighters[1], a.x - a.facing * 60);
            a.y = a.prevY = 40; a.grounded = false; a.groundId = -1; a.vx = a.vy = 0;
            double x0 = a.x;
            a.EnterState(FState.AIR_ATTACK, "bair", true);
            Run(w, 24);
            return (a.x - x0) * a.facing > 6 ? null : $"the back air's kick moved him only {(a.x - x0) * a.facing:0.0}";
        }

        // No move is shared between the stances: each has its own clip and its own numbers.
        public static string TwoWholeSets()
        {
            var d = GameData.Character("duddud");
            foreach (var kv in d.gearMoves) foreach (var (_, hands) in kv.Value)
            {
                if (!hands.EndsWith("H")) continue;
                var a = d.Move(kv.Key); var b = d.Move(hands);
                if (kv.Key.EndsWith("throw") && a.throwData.dmg == b.throwData.dmg && a.throwData.kbg == b.throwData.kbg) return kv.Key + " throws the same in both stances";
                if (kv.Key != "pivotGrab" && (b.anim ?? hands) == (a.anim ?? kv.Key)) return kv.Key + " is the same animation in both stances";
            }
            return null;
        }

        // The Hand Stance's volley: held, he keeps firing, and the stick walks him slowly meanwhile.
        public static string VolleyWalks()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            Swap(w);
            double x0 = a.x;
            int bolts = 0;
            for (int k = 0; k < 90; k++)
            {
                Drive(w, 1, j => k < 20 ? I(0, 0, Btn.Special) : I(a.facing * 0.9, 0, Btn.Special)); // (neutral first: then the stick walks him)

                bolts = Math.Max(bolts, w.projectiles.FindAll(p => p.owner == a.port && p.id == "quickBolt").Count);
            }
            if (a.move != "nspecialH") return "holding special isn't the volley (" + a.move + ")";
            if (bolts < 3) return "the volley didn't keep firing (" + bolts + ")";
            if ((a.x - x0) * a.facing < 2) return "he didn't walk while firing (" + (a.x - x0) + ")";
            return null;
        }

        // Supers and the ultimate are set up: BARRAGE / ROBO-PUMMEL, Arsenal Overdrive played in the match (no cutscene).
        public static string SupersAndUltimate()
        {
            var d = GameData.Character("duddud");
            if (d.supers == null || d.Move(d.supers.super1) == null || d.Move(d.supers.super2) == null) return "his supers aren't set up";
            if (d.breaker == null || d.breaker.scene != null || d.Move(d.breaker.move) == null) return "Arsenal Overdrive isn't an in-match breaker";
            if (d.Move("super2").cmdGrab == null || d.Move("super2Combo") == null) return "Robo-Pummel doesn't catch into its combo";
            double each = 0;
            foreach (var h in d.Move("super2Combo").hits) each += h.dmg;
            if (d.Move("super2Combo").hits.Count < 8 || each < 8) return "Robo-Pummel doesn't hurt punch by punch (" + each + ")";
            return OverdriveTakesTheMiddle();
        }

        // Arsenal Overdrive leaps to over the middle of the stage from wherever he is, and turns to whoever is nearest.
        static string OverdriveTakesTheMiddle()
        {
            var w = World();
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.x = -55; b.x = -70;
            a.facing = 1;
            a.EnterState(FState.SPECIAL, "breaker", true);
            a.stateFrame = 0; // (its first frame is the one about to be played)
            for (int k = 0; k < 24; k++) w.Step(new[] { InputFrame.Neutral, InputFrame.Neutral });
            if (System.Math.Abs(a.x) > 2 || a.y < 15) return $"Arsenal Overdrive didn't take the middle of the stage ({a.x:0}, {a.y:0})";
            return a.facing == System.Math.Sign(b.x - a.x) ? null : "Arsenal Overdrive didn't turn to his rival";
        }

        // A CPU playing him changes stance now and then, and fights in both.
        public static string CpuUsesBoth()
        {
            var w = World();
            var cpus = new[] { new CpuController(0, 7, 11), new CpuController(1, 7, 12) };
            int hands = 0, arms = 0, swaps = 0;
            bool was = false;
            for (int k = 0; k < 60 * 90 && w.phase == "playing"; k++)
            {
                w.Step(new[] { cpus[0].Think(w), cpus[1].Think(w) });
                bool now = w.fighters[0].recon;
                if (now) hands++; else arms++;
                if (now != was) swaps++;
                was = now;
            }
            return swaps >= 2 && hands > 300 && arms > 300 ? null : $"swapped {swaps} times: {hands} frames in the Hand Stance, {arms} in the Arm Stance";
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("Koko: the stance swap", StanceSwap);
            yield return ("Koko: Swap Blast out of a landed hit, both ways", SwapBlast);
            yield return ("Koko: his hands' shots load the cannon, the arms' next shot spends it", CannonLoad);
            yield return ("Koko: the arms reach further and hit harder, the hands come out quicker", StancesApart);
            yield return ("Koko: heavy shot or quick fire", HeavyOrQuick);
            yield return ("Koko: Hand Stance moves", HandMoves);
            yield return ("Koko: rapid jab out of jab 2", RapidJabOutOfJab2);
            yield return ("Koko: two whole movesets", TwoWholeSets);
            yield return ("Koko: every new move lands", BothSetsLand);
            yield return ("Koko: the ankle hook pulls", AnkleHookPulls);
            yield return ("Koko: the pogo bounces", PogoBounces);
            yield return ("Koko: the back air's kick", KickbackPushes);
            yield return ("Koko: walks while firing the volley", VolleyWalks);
            yield return ("Koko: a CPU uses both stances", CpuUsesBoth);
            yield return ("Koko: supers and Arsenal Overdrive", SupersAndUltimate);
        }
    }
}
