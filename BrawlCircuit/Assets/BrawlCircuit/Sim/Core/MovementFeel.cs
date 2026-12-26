// =============================================================================
// MovementFeel.cs - the movement presets (docs/GAMEPLAY_FEEL_PLAN.md; every match plays MatchRules.Movement, SNAP): every fighter's ground speed, air
// control, gravity and falling sped up together by one preset, so the cast's feel can be tried against Smash Ultimate's
// without editing 38 character files.
//   * The presets are data: mechanics.json MOVEMENT_PRESETS, a list of { name, ground, accel, traction, air, airAccel,
//     gravity, fall, turnDashDelay }. Preset 0 is CLASSIC (every factor 1, no turn-dash delay): the game as it was.
//   * Use(i) sets every loaded CharacterDef's movement numbers to its own file's numbers times preset i's factors:
//       ground   walkSpeed, initialDash, runSpeed           accel    walkAccel, runAccel
//       traction traction                                   air      airSpeed, jumpHSpeed
//       airAccel airAccelBase, airAccelAdd                  gravity  gravity
//       fall     maxFall, fastFall
//     and the jumps (fullHop, shortHop, doubleJump) by the square root of the gravity factor, so every jump still reaches
//     the same height (height = speed^2 / 2 gravity): it just gets there and back sooner.
//   * turnDashDelay: a flick back from standing / walking turns the fighter round first (TURN), and only dashes if the
//     stick is still held that way this many frames later (Smash Ultimate's turnaround dash waits 3 frames). A quick tap
//     back (a keyboard key's press) turns round on the spot instead of dashing away. 0: the flick dashes at once.
//   * fullHopHeight / shortHopHeight / doubleJumpHeight: each jump's height times this on top (its speed by the square
//     root), so a full hop clears a Battlefield-sized stage's low platforms as in Smash Ultimate.
//   * shortHopWindow: a ground jump let go of within this many frames of leaving the ground is a short hop; held past
//     them it's a full hop whatever happens after (Smash's rule, with a few frames' grace for a keyboard key's press).
//     0: the classic rule, letting go any time on the way up cuts the jump short (Actions.CutJump).
//   * burstFrames / burstShare: a ground jump's full hop leaps off the floor: its first burstFrames frames cover burstShare
//     of its height, slowing hard, then it floats over the rest under plain gravity (Smash Ultimate's jump: about 4 frames
//     and half the height). It tops out where it always did, sooner. Short hops and air jumps have none. 0: no burst.
//   * mech: Mech constants this preset sets (hitlag, HITBOXES_IN_HITLAG...), every other preset putting them back to
//     mechanics.json's own values.
//   * Mech.MOVEMENT_PACE (mechanics.json) slows every preset alike: speeds times it, accelerations, traction, air friction
//     and gravity times its square (the same motion played slower; jumps the same height). Launches and specials fall by
//     hitGravity / hitMaxFall, the preset's numbers without the pace, so hits and recoveries reach as far as before.
//   * SimWorld.Create calls Use(cfg.movement) for every match, so both machines of an online match (NetSetup.movement)
//     play the same numbers. Nothing else writes these CharacterDef fields.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public static class MovementFeel
    {
        public sealed class Preset
        {
            public string name = "CLASSIC";
            public double ground = 1, accel = 1, traction = 1, air = 1, airAccel = 1, gravity = 1, fall = 1;
            public double fullHopHeight = 1, shortHopHeight = 1, doubleJumpHeight = 1;
            public int turnDashDelay, shortHopWindow, burstFrames;
            public double burstShare = 0.5;
            public Dictionary<string, double> mech = new Dictionary<string, double>();
        }

        static readonly List<Preset> presets = new List<Preset> { new Preset() };
        public static IReadOnlyList<Preset> Presets => presets;
        public static int Current { get; private set; }
        public static int TurnDashDelay => presets[Current].turnDashDelay;
        public static int ShortHopWindow => presets[Current].shortHopWindow;

        // A full hop's burst off the ground, from the speed that would reach its height without one: the speed it leaves the
        // floor at, what it loses a frame, and the frames it lasts (0: none).
        public static int JumpBurst(double hop, double gravity, out double start, out double step)
        {
            var p = presets[Current];
            int n = p.burstFrames;
            start = hop;
            step = 0;
            if (n <= 0 || gravity <= 0 || hop <= 0) return 0;
            double height = hop * hop / (2 * gravity), end = Math.Sqrt(2 * gravity * height * (1 - p.burstShare));
            // n frames at start, start - step, ... cover the burst's share, and the next one would be at `end`
            start = end + Math.Max(0, (height * p.burstShare - n * end) * 2 / (n + 1));
            step = (start - end) / n;
            return n;
        }

        // mechanics.json's own values of every Mech constant any preset sets (put back by a preset that doesn't).
        static readonly Dictionary<string, double> mechBase = new Dictionary<string, double>();

        // A fighter's movement numbers as its file has them, taken the first time Use sees it.
        sealed class Base
        {
            public double walkSpeed, walkAccel, initialDash, runSpeed, runAccel, traction, airSpeed, airAccelBase, airAccelAdd,
                gravity, maxFall, fastFall, fullHop, shortHop, doubleJump, jumpHSpeed, airFriction;
        }
        static readonly Dictionary<CharacterDef, Base> bases = new Dictionary<CharacterDef, Base>();

        // mechanics.json's MOVEMENT_PRESETS (GameData.LoadFromDirectory). Missing: CLASSIC alone.
        public static void Load(object mechanics)
        {
            presets.Clear();
            bases.Clear();
            mechBase.Clear();
            Current = 0;
            foreach (var p in Json.Arr(mechanics, "MOVEMENT_PRESETS") ?? new List<object>())
                presets.Add(new Preset
                {
                    name = Json.Str(p, "name", "PRESET " + (presets.Count + 1)),
                    ground = Json.Num(p, "ground", 1), accel = Json.Num(p, "accel", 1), traction = Json.Num(p, "traction", 1),
                    air = Json.Num(p, "air", 1), airAccel = Json.Num(p, "airAccel", 1), gravity = Json.Num(p, "gravity", 1),
                    fall = Json.Num(p, "fall", 1), turnDashDelay = (int)Json.Num(p, "turnDashDelay", 0),
                    fullHopHeight = Json.Num(p, "fullHopHeight", 1), shortHopHeight = Json.Num(p, "shortHopHeight", 1),
                    doubleJumpHeight = Json.Num(p, "doubleJumpHeight", 1), shortHopWindow = (int)Json.Num(p, "shortHopWindow", 0),
                    burstFrames = (int)Json.Num(p, "burstFrames", 0), burstShare = Math.Max(0, Math.Min(0.9, Json.Num(p, "burstShare", 0.5))),
                    mech = MechOf(p),
                });
            if (presets.Count == 0) presets.Add(new Preset());
            foreach (var p in presets)
                foreach (var k in p.mech.Keys)
                    if (!mechBase.ContainsKey(k) && MechField(k) is System.Reflection.FieldInfo fi) mechBase[k] = (double)fi.GetValue(null);
        }

        static Dictionary<string, double> MechOf(object preset)
        {
            var d = new Dictionary<string, double>();
            if (preset is Dictionary<string, object> o && o.TryGetValue("mech", out var m) && m is Dictionary<string, object> mo)
                foreach (var kv in mo) if (kv.Value is double v) d[kv.Key] = v;
            return d;
        }

        static System.Reflection.FieldInfo MechField(string name)
        {
            var fi = typeof(Mech).GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            return fi != null && !fi.IsLiteral && fi.FieldType == typeof(double) ? fi : null;
        }

        public static int Clamp(int i) => Math.Max(0, Math.Min(presets.Count - 1, i));

        // Every loaded fighter (forms too) on preset i.
        public static void Use(int i)
        {
            Current = Clamp(i);
            var p = presets[Current];
            double pace = Mech.MOVEMENT_PACE > 0 ? Mech.MOVEMENT_PACE : 1, pace2 = pace * pace;
            double jump = Math.Sqrt(p.gravity * pace2);
            foreach (var kv in mechBase)
                MechField(kv.Key)?.SetValue(null, p.mech.TryGetValue(kv.Key, out var v) ? v : kv.Value);
            foreach (var d in GameData.AllDefs)
            {
                if (!bases.TryGetValue(d, out var b))
                {
                    b = new Base
                    {
                        walkSpeed = d.walkSpeed, walkAccel = d.walkAccel, initialDash = d.initialDash, runSpeed = d.runSpeed,
                        runAccel = d.runAccel, traction = d.traction, airSpeed = d.airSpeed, airAccelBase = d.airAccelBase,
                        airAccelAdd = d.airAccelAdd, gravity = d.gravity, maxFall = d.maxFall, fastFall = d.fastFall,
                        fullHop = d.fullHop, shortHop = d.shortHop, doubleJump = d.doubleJump, jumpHSpeed = d.jumpHSpeed,
                        airFriction = d.airFriction,
                    };
                    bases[d] = b;
                }
                d.walkSpeed = b.walkSpeed * p.ground * pace;
                d.initialDash = b.initialDash * p.ground * pace;
                d.runSpeed = b.runSpeed * p.ground * pace;
                d.walkAccel = b.walkAccel * p.accel * pace2;
                d.runAccel = b.runAccel * p.accel * pace2;
                d.traction = b.traction * p.traction * pace2;
                d.airSpeed = b.airSpeed * p.air * pace;
                d.jumpHSpeed = b.jumpHSpeed * p.air * pace;
                d.airAccelBase = b.airAccelBase * p.airAccel * pace2;
                d.airAccelAdd = b.airAccelAdd * p.airAccel * pace2;
                d.airFriction = b.airFriction * pace2;
                d.gravity = b.gravity * p.gravity * pace2;
                d.maxFall = b.maxFall * p.fall * pace;
                d.hitGravity = b.gravity * p.gravity;
                d.hitMaxFall = b.maxFall * p.fall;
                d.fastFall = b.fastFall * p.fall * pace;
                d.fullHop = b.fullHop * jump * Math.Sqrt(p.fullHopHeight);
                d.shortHop = b.shortHop * jump * Math.Sqrt(p.shortHopHeight);
                d.doubleJump = b.doubleJump * jump * Math.Sqrt(p.doubleJumpHeight);
            }
        }
    }
}
