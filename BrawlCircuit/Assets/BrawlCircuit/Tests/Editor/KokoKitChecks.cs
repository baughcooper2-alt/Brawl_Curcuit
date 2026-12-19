// =============================================================================
// KokoKitChecks.cs - Koko's v5 kit (data/characters/duddud.json; Sim/Engine/Gadgets.cs): the Ammo Swap / Overcharge (reload,
// overcharged shots, the mid-combo shockwave tap), the rapid jab out of his jab 2, the tripping tail sweep, walking while he
// fires his Twin Blaster Volley, and his supers and Arsenal Overdrive set up. Each returns null on success or a failure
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

        // Down special on the ground: the reload, and then his next shots (OverchargeSpec.shots of them) are bigger and harder.
        public static string OverchargeShots()
        {
            var w = World();
            var a = w.fighters[0];
            var oc = GameData.Character("duddud").overcharge;
            if (oc == null) return "Koko has no overcharge";
            Run(w, 30);
            Drive(w, 1, k => I(0, -1, Btn.Special));
            if (a.move != "dspecial") return "down special isn't the reload (" + a.move + ")";
            Run(w, 70);
            if (a.overcharge != oc.shots) return "the reload didn't overcharge him (" + a.overcharge + ")";
            Projectile shot = null;
            for (int k = 0; k < 60 && shot == null; k++)
            {
                Drive(w, 1, j => k == 0 ? I(0, 0, Btn.Special) : InputFrame.Neutral);
                shot = w.projectiles.Find(p => p.owner == a.port && p.id == "bolt");
            }
            if (shot == null) return "his volley didn't fire (" + a.move + ")";
            if (shot.big <= 1 || shot.power <= 1) return "the shot after the reload wasn't overcharged (" + shot.big + ", " + shot.power + ")";
            if (a.overcharge != oc.shots - 1) return "the overcharged shot wasn't spent (" + a.overcharge + ")";
            return null;
        }

        // Down special just after landing a hit: the shockwave tap, not the reload.
        public static string OverchargeTapMidCombo()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            a.landedAt = w.frame;
            Drive(w, 1, k => I(0, -1, Btn.Special));
            if (a.move != "dspecialTap") return "down special mid-combo isn't the tap (" + a.move + ")";
            bool wave = false;
            for (int k = 0; k < 12 && !wave; k++) { Run(w, 1); wave = w.projectiles.Exists(p => p.owner == a.port && p.id == "shockwave"); }
            if (!wave) return "the tap didn't send out its shockwave";
            if (a.overcharge != 0) return "the tap overcharged him";
            return null;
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

        // The down tilt (tail sweep) trips.
        public static string TailSweepTrips()
        {
            var w = World();
            var a = w.fighters[0];
            var v = w.fighters[1];
            Run(w, 30);
            v.x = v.prevX = a.x + a.facing * 6;
            v.vx = 0;
            Drive(w, 8, k => I(0, -1, 0)); // (crouched first: a down tilt, not a smash)
            Drive(w, 1, k => I(0, -1, Btn.Attack));
            if (a.move != "dtilt") return "down + Attack isn't his down tilt (" + a.move + ")";
            bool tripped = false;
            for (int k = 0; k < 40 && !tripped; k++) { Run(w, 1); tripped = v.tripped; }
            if (!tripped) return "the tail sweep didn't trip (" + v.state + ", " + v.percent + "%)";
            return null;
        }

        // Twin Blaster Volley: held, he keeps firing, and the stick walks him slowly meanwhile.
        public static string VolleyWalks()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            double x0 = a.x;
            int bolts = 0;
            for (int k = 0; k < 90; k++)
            {
                Drive(w, 1, j => k < 20 ? I(0, 0, Btn.Special) : I(a.facing * 0.9, 0, Btn.Special)); // (neutral first: then the stick walks him)

                bolts = Math.Max(bolts, w.projectiles.FindAll(p => p.owner == a.port && p.id == "bolt").Count);
            }
            if (a.move != "nspecial") return "holding special isn't the volley (" + a.move + ")";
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
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("Koko: overcharged shots", OverchargeShots);
            yield return ("Koko: overcharge tap mid-combo", OverchargeTapMidCombo);
            yield return ("Koko: rapid jab out of jab 2", RapidJabOutOfJab2);
            yield return ("Koko: tail sweep trips", TailSweepTrips);
            yield return ("Koko: walks while firing the volley", VolleyWalks);
            yield return ("Koko: supers and Arsenal Overdrive", SupersAndUltimate);
        }
    }
}
