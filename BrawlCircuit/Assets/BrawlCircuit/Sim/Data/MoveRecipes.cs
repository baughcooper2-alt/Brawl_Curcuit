// =============================================================================
// MoveRecipes.cs - QUICK START in the Move Lab's STUDIO (GameUI.MoveStudio.cs, docs/MOVE_LAB.md): a whole move from a
// recipe and a few plain choices, for someone who has never animated. Each recipe is a set of key poses written with the
// basics that make an attack read well:
//   * WIND-UP: the hitting part pulls back and the body coils the other way first (anticipation);
//   * STRIKE: it gets to the hit pose fast, the body's weight going with it (the other arm pulls back, the hips push);
//   * FOLLOW-THROUGH: it carries on a little past the hit, holds, then eases back to standing (CustomAnim eases every
//     part back to nothing on the last frame).
// The choices change the numbers, never the shape, so every mix still looks like the move:
//   SIDE (right / left: the parts mirrored), SPEED (quick / normal / heavy: the frames, and damage to match), POWER
//   (light / medium / strong), REACH (short / normal / long: how far it goes, how big the hit is), WIND-UP (small / normal /
//   big: how far it pulls back first) and LAUNCH (the recipe's own, forward, up, low or down).
// The result is an ordinary CustomAnim (frozen standing pose + keys + one hit point), so everything in the studio still
// works on it: drag the dots to change it, then put it in a move.
// Offsets are in body heights from the standing pose: ahead, up, side (toward the camera). No Unity in here.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public class MoveRecipe
    {
        public string id, name, tip, type, part, slot;
        public double angle;        // the launch it has on AUTO
        public bool fists = true;   // the hands shut through it
        // (phase, part, ahead, up, side): phase 0 wind-up, 1 strike, 2 follow-through. `main`: the hitting part's keys, which
        // REACH stretches.
        public (int phase, string part, double a, double u, double s, bool main)[] keys;
    }

    public class RecipeChoices
    {
        public int side;        // 0 right, 1 left
        public int speed = 1;   // 0 quick, 1 normal, 2 heavy
        public int power = 1;   // 0 light, 1 medium, 2 strong
        public int reach = 1;   // 0 short, 1 normal, 2 long
        public int windup = 1;  // 0 small, 1 normal, 2 big
        public int launch;      // 0 auto (the recipe's), 1 forward, 2 up, 3 low, 4 down

        public RecipeChoices Copy() => (RecipeChoices)MemberwiseClone();
    }

    public static class MoveRecipes
    {
        public static readonly string[] Sides = { "RIGHT", "LEFT" };
        public static readonly string[] Speeds = { "QUICK", "NORMAL", "HEAVY" };
        public static readonly string[] Powers = { "LIGHT", "MEDIUM", "STRONG" };
        public static readonly string[] Reaches = { "SHORT", "NORMAL", "LONG" };
        public static readonly string[] Windups = { "SMALL", "NORMAL", "BIG" };
        public static readonly string[] Launches = { "AUTO", "FORWARD", "UP", "LOW", "DOWN" };
        static readonly double[] LaunchAngles = { -1, 40, 85, 20, 270 };

        // Frames: (wind-up peak, strike lands, follow-through peak, last frame) for quick / normal / heavy.
        static readonly int[][] Timing = { new[] { 3, 5, 8, 17 }, new[] { 6, 9, 13, 27 }, new[] { 12, 16, 21, 40 } };
        static readonly double[] SpeedDmg = { 0.75, 1, 1.35 };   // slower moves hit harder: it keeps them fair
        static readonly double[] PowerDmg = { 0.7, 1, 1.3 };
        static readonly double[] PowerLaunch = { 0.75, 1, 1.3 };
        static readonly double[] ReachMul = { 0.75, 1, 1.25 };
        static readonly double[] WindupMul = { 0.5, 1, 1.7 };

        static (int, string, double, double, double, bool) K(int phase, string part, double a, double u, double s = 0, bool main = false) => (phase, part, a, u, s, main);

        public static readonly MoveRecipe[] All =
        {
            new MoveRecipe { id = "jab", name = "JAB", type = "punch", part = "fist.r", slot = "jab1", angle = 40,
                tip = "A quick straight punch. Good first attack (the A button).",
                keys = new[] { K(0, "arm.r", -0.06, 0.01, 0, true), K(0, "torso", -0.02, 0),
                               K(1, "arm.r", 0.34, 0.03, 0, true), K(1, "torso", 0.04, 0), K(1, "arm.l", -0.05, 0),
                               K(2, "arm.r", 0.36, 0.02, 0, true), K(2, "torso", 0.05, 0) } },
            new MoveRecipe { id = "cross", name = "BIG PUNCH", type = "punch", part = "fist.r", slot = "ftilt", angle = 38,
                tip = "A big punch thrown with the whole body: steps into it.",
                keys = new[] { K(0, "arm.r", -0.14, 0.03, 0, true), K(0, "torso", -0.06, 0), K(0, "body", -0.03, -0.02), K(0, "arm.l", 0.06, 0.02),
                               K(1, "arm.r", 0.44, 0.05, 0, true), K(1, "torso", 0.09, -0.01), K(1, "body", 0.06, -0.03), K(1, "arm.l", -0.08, -0.01),
                               K(2, "arm.r", 0.47, 0.03, 0, true), K(2, "torso", 0.11, -0.02), K(2, "body", 0.07, -0.03) } },
            new MoveRecipe { id = "uppercut", name = "UPPERCUT", type = "punch", part = "fist.r", slot = "utilt", angle = 85,
                tip = "Dips down, then punches straight up. Sends them up.",
                keys = new[] { K(0, "arm.r", 0.04, -0.14, 0, true), K(0, "body", 0, -0.06), K(0, "torso", 0.05, -0.02),
                               K(1, "arm.r", 0.16, 0.42, 0, true), K(1, "body", 0.02, 0.03), K(1, "torso", -0.03, 0.02), K(1, "arm.l", -0.06, -0.04),
                               K(2, "arm.r", 0.12, 0.48, 0, true), K(2, "body", 0.02, 0.04), K(2, "torso", -0.05, 0.02) } },
            new MoveRecipe { id = "hammer", name = "HAMMER SLAM", type = "body", part = "fist.r", slot = "fsmash", angle = 30,
                tip = "Both fists raised high, then slammed down in front. A heavy finisher.",
                keys = new[] { K(0, "arm.r", 0.0, 0.42, 0, true), K(0, "arm.l", 0.0, 0.42), K(0, "torso", -0.08, 0.02), K(0, "body", -0.02, 0.02),
                               K(1, "arm.r", 0.36, -0.08, 0, true), K(1, "arm.l", 0.34, -0.08), K(1, "torso", 0.14, -0.04), K(1, "body", 0.05, -0.06),
                               K(2, "arm.r", 0.38, -0.12, 0, true), K(2, "arm.l", 0.36, -0.12), K(2, "torso", 0.16, -0.05), K(2, "body", 0.05, -0.07) } },
            new MoveRecipe { id = "elbow", name = "ELBOW", type = "punch", part = "elbow.r", slot = "jab2", angle = 45,
                tip = "A short, sharp elbow. Close range.",
                keys = new[] { K(0, "elbow.r", -0.08, 0.02, 0, true), K(0, "arm.r", -0.04, 0.06), K(0, "torso", -0.04, 0),
                               K(1, "elbow.r", 0.24, 0.06, 0, true), K(1, "arm.r", 0.10, 0.10), K(1, "torso", 0.07, 0), K(1, "body", 0.03, 0),
                               K(2, "elbow.r", 0.27, 0.05, 0, true), K(2, "arm.r", 0.12, 0.09), K(2, "torso", 0.08, 0) } },
            new MoveRecipe { id = "frontkick", name = "FRONT KICK", type = "kick", part = "foot.r", slot = "ftilt", angle = 40,
                tip = "Knee up, then the foot pushed straight out.",
                keys = new[] { K(0, "leg.r", 0.08, 0.22, 0, true), K(0, "torso", -0.03, 0),
                               K(1, "leg.r", 0.46, 0.28, 0, true), K(1, "torso", -0.08, 0), K(1, "body", -0.02, 0), K(1, "arm.r", -0.06, 0), K(1, "arm.l", 0.04, 0.02),
                               K(2, "leg.r", 0.48, 0.27, 0, true), K(2, "torso", -0.09, 0) } },
            new MoveRecipe { id = "highkick", name = "HIGH KICK", type = "kick", part = "foot.r", slot = "usmash", angle = 80,
                tip = "A big kick swung up high. Sends them up.",
                keys = new[] { K(0, "leg.r", -0.06, 0.04, 0, true), K(0, "torso", 0.05, -0.02), K(0, "body", 0, -0.03),
                               K(1, "leg.r", 0.24, 0.62, 0, true), K(1, "torso", -0.14, 0), K(1, "body", -0.03, 0.01), K(1, "arm.r", -0.08, -0.05), K(1, "arm.l", 0.05, 0.05),
                               K(2, "leg.r", 0.14, 0.68, 0, true), K(2, "torso", -0.16, 0) } },
            new MoveRecipe { id = "sweep", name = "LOW SWEEP", type = "kick", part = "foot.r", slot = "dtilt", angle = 20,
                tip = "Crouches and sweeps a leg along the floor. Keeps them low.",
                keys = new[] { K(0, "body", 0, -0.10), K(0, "leg.r", -0.04, 0.04, 0, true), K(0, "torso", 0.06, -0.02),
                               K(1, "body", 0.02, -0.16), K(1, "leg.r", 0.48, 0.03, 0, true), K(1, "torso", 0.10, -0.04), K(1, "arm.l", 0.06, -0.10),
                               K(2, "body", 0.02, -0.16), K(2, "leg.r", 0.52, 0.03, 0, true), K(2, "torso", 0.11, -0.04) } },
            new MoveRecipe { id = "stomp", name = "STOMP", type = "kick", part = "foot.r", slot = "dsmash", angle = 270,
                tip = "Foot raised high, then stamped down in front. Hits them into the floor.", fists = true,
                keys = new[] { K(0, "leg.r", 0.10, 0.32, 0, true), K(0, "torso", -0.04, 0.02), K(0, "arm.r", 0.02, 0.06), K(0, "arm.l", 0.02, 0.06),
                               K(1, "leg.r", 0.24, 0.0, 0, true), K(1, "body", 0.03, -0.06), K(1, "torso", 0.08, -0.03), K(1, "arm.r", -0.04, -0.04), K(1, "arm.l", -0.04, -0.04),
                               K(2, "leg.r", 0.25, 0.0, 0, true), K(2, "body", 0.03, -0.07), K(2, "torso", 0.09, -0.03) } },
            new MoveRecipe { id = "knee", name = "KNEE", type = "kick", part = "knee.r", slot = "nair", angle = 60,
                tip = "A knee driven up and forward. Good in the air.",
                keys = new[] { K(0, "leg.r", -0.04, 0.02), K(0, "torso", 0.03, 0),
                               K(1, "leg.r", 0.14, 0.30), K(1, "knee.r", 0.24, 0.30, 0, true), K(1, "torso", -0.05, 0), K(1, "arm.r", -0.05, 0.02), K(1, "arm.l", -0.05, 0.02),
                               K(2, "leg.r", 0.15, 0.32), K(2, "knee.r", 0.26, 0.32, 0, true), K(2, "torso", -0.06, 0) } },
            new MoveRecipe { id = "headbutt", name = "HEADBUTT", type = "body", part = "head", slot = "ftilt", angle = 45, fists = true,
                tip = "Leans back, then snaps the head forward.",
                keys = new[] { K(0, "torso", -0.10, 0.01, 0, true), K(0, "body", -0.03, 0), K(0, "arm.r", -0.04, -0.03), K(0, "arm.l", -0.04, -0.03),
                               K(1, "torso", 0.20, -0.05, 0, true), K(1, "head", 0.06, -0.03), K(1, "body", 0.07, -0.02),
                               K(2, "torso", 0.22, -0.06, 0, true), K(2, "head", 0.07, -0.03), K(2, "body", 0.08, -0.02) } },
            new MoveRecipe { id = "charge", name = "SHOULDER CHARGE", type = "body", part = "body", slot = "dashAttack", angle = 40, fists = true,
                tip = "Lowers the shoulder and rams forward. Good as a running attack.",
                keys = new[] { K(0, "body", -0.06, -0.04, 0, true), K(0, "torso", 0.06, -0.02), K(0, "arm.r", -0.04, -0.04), K(0, "arm.l", 0.04, -0.02),
                               K(1, "body", 0.30, -0.04, 0, true), K(1, "torso", 0.14, -0.04), K(1, "arm.r", -0.10, -0.06), K(1, "arm.l", 0.08, 0.02),
                               K(2, "body", 0.34, -0.04, 0, true), K(2, "torso", 0.14, -0.04) } },
        };

        public static MoveRecipe Find(string id) => Array.Find(All, r => r.id == id) ?? All[0];

        static string Mirror(string part) =>
            part.EndsWith(".r") ? part.Substring(0, part.Length - 2) + ".l" : part.EndsWith(".l") ? part.Substring(0, part.Length - 2) + ".r" : part;

        // The fighter's move this recipe goes in first (its own slot, else the nearest one the fighter has).
        public static string Slot(MoveRecipe r, IList<string> moves)
        {
            if (moves.Contains(r.slot)) return r.slot;
            foreach (var m in new[] { "ftilt", "jab1", "jab" }) if (moves.Contains(m)) return m;
            return moves.Count > 0 ? moves[0] : r.slot;
        }

        // The whole move. `standing`: the fighter's standing clip (the pose it starts and ends in).
        public static CustomAnim Make(MoveRecipe r, RecipeChoices c, string name, string standing)
        {
            var t = Timing[Clamp(c.speed, 2)];
            double reach = ReachMul[Clamp(c.reach, 2)], wind = WindupMul[Clamp(c.windup, 2)];
            bool left = c.side == 1;
            var type = CustomAnims.Type(r.type);
            var a = new CustomAnim
            {
                name = name, baseClip = standing, baseFrom = 0, baseTo = 0, frames = t[3] + 1, type = r.type,
                dmg = Math.Round(type.dmg * SpeedDmg[Clamp(c.speed, 2)] * PowerDmg[Clamp(c.power, 2)] * 2) / 2,
                angle = c.launch > 0 ? LaunchAngles[Clamp(c.launch, 4)] : r.angle,
                power = Math.Round(PowerLaunch[Clamp(c.power, 2)] * (c.speed == 2 ? 1.1 : c.speed == 0 ? 0.9 : 1), 2),
            };
            foreach (var k in r.keys)
            {
                int f = t[k.phase];
                double m = k.phase == 0 ? wind : k.main ? reach : 1;
                double ahead = k.a * (k.phase == 0 || k.main ? m : 1), up = k.u * (k.phase == 0 ? wind : k.main ? 1 + (reach - 1) * 0.5 : 1);
                a.SetKey(left ? Mirror(k.part) : k.part, f, ahead, up, left ? -k.s : k.s);
            }
            // a hold just past the follow-through on the hitting part (so the hit pose reads), then the ease back to standing
            string mainPart = null;
            foreach (var k in r.keys) if (k.main) mainPart = left ? Mirror(k.part) : k.part;
            if (mainPart != null && a.KeyAt(mainPart, t[2]) is CustomKey fk)
            {
                int hold = t[2] + Math.Max(1, (t[3] - t[2]) / 4);
                a.SetKey(mainPart, hold, fk.ahead * 0.92, fk.up * 0.92, fk.side);
            }
            if (r.fists)
            {
                a.SetGrip("hands", 0, 1);
                a.SetGrip("hand.r", 0, 1);
                a.SetGrip("hand.l", 0, 1);
            }
            string hitPart = left ? Mirror(r.part) : r.part;
            int len = Math.Max(2, t[2] - t[1] + (c.speed == 2 ? 1 : 0));
            a.hits.Add(new CustomHit { f = Math.Max(0, t[1] - 1), part = hitPart, len = len, r = Math.Round(type.r * (0.85 + 0.15 * reach) * 2) / 2 });
            return a;
        }

        // The choices in words (the studio's line under QUICK START).
        public static string Describe(MoveRecipe r, RecipeChoices c, CustomAnim a) =>
            r.name + ": " + a.frames + " frames (" + Math.Round(a.frames / 60.0, 2) + " s), hits on frame " + a.ImpactFrame() + ", " + a.dmg + "% damage";

        static int Clamp(int v, int max) => Math.Max(0, Math.Min(max, v));
    }
}
