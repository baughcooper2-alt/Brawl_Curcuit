// =============================================================================
// Mech.cs - global mechanics tuning (port of src/core/constants.js).
// Values are loaded from mechanics.json (exported by tools/export-data.mjs),
// so the JS prototype and Unity share ONE source of truth.
// =============================================================================
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public class TimingSpec
    {
        public int total, intA = -1, intB = -1, landing, gravityOff, rise, cancel;
        public double distance, speed, decay;

        public bool InWindow(int frame) => intA >= 0 && frame >= intA && frame <= intB;

        public static TimingSpec From(object o)
        {
            var t = new TimingSpec
            {
                total = Json.Int(o, "total"),
                landing = Json.Int(o, "landing"),
                gravityOff = Json.Int(o, "gravityOff"),
                rise = Json.Int(o, "rise"),
                cancel = Json.Int(o, "cancel"),
                distance = Json.Num(o, "distance"),
                speed = Json.Num(o, "speed"),
                decay = Json.Num(o, "decay"),
            };
            var w = Json.Arr(o, "intangible");
            if (w != null) { t.intA = (int)(double)w[0]; t.intB = (int)(double)w[1]; }
            return t;
        }
    }

    public static class Mech
    {
        public const double TickRate = 60;
        public const double HYPNO_WALK = 0.6; // the stick a hypnotized fighter walks with (a walk, never a dash)
        // Smash attacks hold for SMASH_EXTRA_HOLD frames (2 seconds) past their move's charge.max: the first charge.max frames
        // build damage at the move's own rate, the rest only add up to SMASH_CHARGE_EXTRA more (9%) by the end of the hold.
        public const int SMASH_EXTRA_HOLD = 120;
        public const double SMASH_CHARGE_EXTRA = 0.09;
        public static bool Loaded;

        // Input
        public static double BUFFER_FRAMES, STICK_DEADZONE, STICK_WALK_MIN, WALK_CREEP, WALK_CURVE_TO, STICK_TILT, STICK_SMASH, STICK_FLICK_FROM, SMASH_WINDOW,
            CROUCH_Y, PLATFORM_DROP_Y, FASTFALL_Y, TAPJUMP_Y, CSTICK_THRESHOLD;
        // Ground / air
        // MOVEMENT_PACE: every fighter's movement on every MOVEMENT preset played this much slower (MovementFeel.Use):
        // speeds times it, accelerations and gravity times its square, so jumps keep their height and take longer
        public static double MOVEMENT_PACE = 1;
        public static double JUMP_SQUAT, LANDING_LAG_NORMAL, TURN_FRAMES, DASH_TURN_MIN_FRAME, SKID_FRAMES, RUN_TURN_FRAMES,
            FASTFALL_MIN_VY, PLATFORM_DROP_FRAMES;
        // Knockback. A tumble launch plays out LAUNCH_BURST_MAX times faster at LAUNCH_BURST_FULL knockback (from 1 at the
        // tumble threshold): the same arc, sooner (Combat.LaunchScale). Holding the stick across it bends it up to
        // LAUNCH_BEND_MAX degrees, LAUNCH_BEND_RATE a frame (Physics.BendLaunch).
        public static double LAUNCH_BURST_MAX = 1, LAUNCH_BURST_FULL, LAUNCH_BEND_RATE, LAUNCH_BEND_MAX;
        public static double KB_WEIGHT_CONST, KB_MULT, KB_ADD, HITSTUN_MULT, LAUNCH_SPEED_MULT, LAUNCH_DECAY, TUMBLE_THRESHOLD,
            ONE_V_ONE_DAMAGE_MULT, DI_MAX_DEG, LSI_UP, LSI_DOWN, SDI_DISTANCE, SDI_THRESHOLD, CROUCH_CANCEL_KB, CROUCH_CANCEL_HITLAG,
            HITLAG_BASE, HITLAG_PER_DMG, HITLAG_MAX, HITLAG_HEAVY_FROM, HITLAG_HEAVY_PER_DMG, RAGE_MIN_PERCENT, RAGE_MAX_PERCENT, RAGE_MAX_MULT, HITSTUN_AIRDODGE_CANCEL,
            HITSTUN_AERIAL_CANCEL, HITSTUN_CANCEL_SPEED, GROUND_BOUNCE_SPEED, GROUND_BOUNCE_MULT, CLANK_RANGE;
        // Up throws send them higher (Combat.UpThrowLift): UPTHROW_LIFT more knockback, fading out as the throw's own knockback
        // reaches UPTHROW_LIFT_FADE, then all of it UPTHROW_PER_PERCENT more a percent (to UPTHROW_PERCENT_CAP): higher the
        // higher their percent.
        public static double UPTHROW_LIFT, UPTHROW_LIFT_FADE, UPTHROW_PER_PERCENT = 0.003, UPTHROW_PERCENT_CAP = 200;
        public static double[] STALE_TABLE;
        public static double FRESH_BONUS, SHORT_HOP_AERIAL_DAMAGE;
        // Shield. A perfect shield (parry, as in Smash Ultimate): letting go of the shield opens PARRY_WINDOW frames of the
        // SHIELD_DROP_FRAMES it takes to drop (the rest are open); a blow landing in them is parried, no shield damage and no
        // shieldstun, and freezes its attacker PARRY_ATTACKER_EXTRA_HITLAG frames longer than a shield hit would (none for a
        // projectile) and the parrier PARRY_DEFENDER_EXTRA_HITLAG longer (so they move first). A tapped shield stays up
        // SHIELD_MIN_HOLD - 1 frames first. After shieldstun the shield is held SHIELD_STUN_LOCK frames more before it can
        // be dropped or grabbed out of (a jump or an up special out of it doesn't wait).
        public static double PARRY_DEFENDER_EXTRA_HITLAG = 8, SHIELD_STUN_LOCK = 4;
        // ...and what it earns them: this much of the Surge Meter (x the rules' SURGE SPEED), and this much of the shield back.
        public static double PARRY_SURGE = 12, PARRY_SHIELD = 15;
        // 1: an attacker frozen in hitlag keeps its hitboxes out (Smash Ultimate); 0: they're out of play until it ends.
        // Set by the GAME RULES' MOVEMENT presets (MovementFeel, mechanics.json MOVEMENT_PRESETS "mech").
        public static double HITBOXES_IN_HITLAG;
        // Air mobility (MOVEMENT presets' "mech"): AIR_DODGES air dodges each time in the air (1: Smash's one); AIRDODGE_CANCEL
        // (0 off): from this frame of an air dodge, once its invincibility is over, a jump or an aerial may cut it short;
        // ROLL_JUMP_CANCEL (0 off): the same for a jump out of a roll.
        public static double AIR_DODGES = 1, AIRDODGE_CANCEL = 0, ROLL_JUMP_CANCEL = 0;
        public static double SHIELD_MAX, SHIELD_DEPLETE, SHIELD_REGEN, SHIELD_DAMAGE_MULT, SHIELD_DROP_FRAMES, PARRY_WINDOW,
            PARRY_ATTACKER_EXTRA_HITLAG, SHIELDSTUN_MULT, SHIELDSTUN_AERIAL_MULT, SHIELDSTUN_PROJECTILE_MULT, SHIELD_PUSH_MULT,
            SHIELD_PUSH_BASE, SHIELD_PUSH_MAX, SHIELD_MIN_HOLD, SHIELD_BREAK_VY, SHIELD_BREAK_STUN_BASE, SHIELD_BREAK_STUN_MIN;
        // Dodges / tech / ledge / grabs / match
        public static TimingSpec SPOTDODGE, ROLL, ROLL_BACK, AIRDODGE_NEUTRAL, AIRDODGE_DIR, TECH_INPLACE, TECH_ROLL, GETUP, GETUP_ROLL,
            GETUP_ATTACK, LEDGE_GETUP, LEDGE_ROLL, LEDGE_JUMP, LEDGE_ATTACK;
        public static double BLOCK_SLOTS, BLOCK_MAX_PER_FIGHTER; // buildable blocks (SimWorld)
        public static double BODY_PUSH_WIDTH = 0.6; // jostling (SimWorld.PushFighters): push box half-width = ecbW x this (unless "jostleW")
        // Jostling: each tick an overlapping pair is pushed apart by JOSTLE_RATE x their overlap, and never left overlapping by
        // more than JOSTLE_MAX_OVERLAP of their push boxes' combined half-widths; the spring moves them at most JOSTLE_MAX_STEP
        // a tick (a deep overlap left by a roll eases apart instead of jumping).
        // Hitbox interpolation (Combat.GetActiveHitboxes): nothing is stretched across a move of more than HITBOX_SWEEP_MAX in a
        // tick (a teleport), and a swing's next box only carries on from the last one within HITBOX_ARC_MAX x their radii.
        public static double HITBOX_SWEEP_MAX = 40, HITBOX_ARC_MAX = 3;
        public static double JOSTLE_RATE = 0.4, JOSTLE_MAX_OVERLAP = 0.3, JOSTLE_MAX_STEP = 3;
        // Grabs and jabs reach a little further: the fighter steps into them, this many times his height over the startup (Actions.Reach)
        public static double GRAB_REACH = 0.07, JAB_REACH = 0.04;
        // A held victim is kept out of the holder's body (Actions.KeepClear): an ellipse GRAB_CLEAR_WIDTH x both bodies'
        // half-widths (their hurtboxes) across, GRAB_CLEAR_HEIGHT x his height high from his feet
        public static double GRAB_CLEAR_WIDTH = 0.9, GRAB_CLEAR_HEIGHT = 0.9;
        public static double DODGE_STALE_ADD, DODGE_STALE_MAX, DODGE_STALE_DECAY, TECH_WINDOW, TECH_LOCKOUT, KNOCKDOWN_BOUNCE,
            KNOCKDOWN_WAIT_MAX, LEDGE_BOX_X, LEDGE_INWARD_TOLERANCE, LEDGE_GRACE_SLANTED, LEDGE_GRACE_FLAT, LEDGE_GRACE_SPEED, LEDGE_CATCH_FRAMES, LEDGE_INTANGIBLE_FIRST, LEDGE_HANG_MAX,
            LEDGE_REGRAB_LOCK, LEDGE_TRUMP_FRAMES, GRAB_HOLD_BASE, GRAB_HOLD_PER_PERCENT, GRAB_MASH_REDUCE, GRAB_RELEASE_FRAMES,
            GRAB_RELEASE_PUSH, GRAB_ACTIONABLE, KO_WAIT, RESPAWN_MAX_WAIT, RESPAWN_INVINCIBLE, COUNTDOWN_FRAMES;
        // Frames on the respawn pad before a press lets go of it (RESPAWN_MAX_WAIT: it goes by itself)
        public static double RESPAWN_MIN_WAIT = 14;
        // A chase: an air hit on a rival with both of them off the stage (Combat.Chase) gives the hitter an air jump and an air
        // dodge back, and this much of the Surge Meter (x the rules' SURGE SPEED), once until they next touch the ground.
        public static double CHASE_SURGE = 2.4;
        // The Surge Meter (the GAME RULES' SURGE METER on, Engine/Surge.cs): it fills by itself over SURGE_FILL_SECONDS of play,
        // a little (SURGE_PER_HIT) for each percent of damage dealt (none for SURGE_SPENT_HOLD frames after spending
        // bars: a super's own hits don't pay for the next) and, the main way, SURGE_PER_DAMAGE for each percent taken
        // (all x the rules' SURGE SPEED), in SURGE_BARS bars that
        // stay until they're spent (Engine/Meter.cs): one amplifies a special pressed into within AMP_WINDOW frames of its
        // start, BURST_BARS break out of a combo (BURST_*: rivals within BURST_RADIUS pushed off, BURST_INTANGIBLE frames untouchable),
        // all of them the Circuit Breaker. (SURGE_READY_FRAMES: no longer used, kept for old mechanics files.) The Circuit Breaker holds the
        // match BREAKER_FRAMES (its cinematic), then deals every rival BREAKER_DAMAGE and launches them (BREAKER_BKB / BREAKER_KBG,
        // BREAKER_ANGLE degrees up and away from whoever unleashed it).
        public static double SURGE_BARS = 3, AMP_WINDOW = 14, BURST_RADIUS = 34, BURST_KB = 75, BURST_INTANGIBLE = 40, BURST_BARS = 3;
        public static double SURGE_FILL_SECONDS = 240, SURGE_PER_HIT = 0.099, SURGE_PER_DAMAGE = 0.15, SURGE_SPENT_HOLD = 360, SURGE_READY_FRAMES = 1200,
            BREAKER_FRAMES = 240, BREAKER_DAMAGE = 60, BREAKER_BKB = 30, BREAKER_KBG = 25, BREAKER_ANGLE = 80;
        // A fighter's own Circuit Breaker (Engine/Breaker.cs): the match holds BREAKER_CALL_FRAMES first (0: none, straight in). A
        // cutscene's catch slows the match to SLOWMO_RATE for SLOWMO_SECONDS of real time before it cuts to the cutscene. A
        // breaker's last throw on someone over its killAt percent launches them this hard (a KO from anywhere).
        public static double BREAKER_CALL_FRAMES = 0, SLOWMO_SECONDS = 1, SLOWMO_RATE = 0.25, BREAKER_KILL_KB = 420;
        // A tie when time runs out (Engine/Clock.cs): the tied fight it out, one stock each, starting at this percent.
        public static double SUDDEN_DEATH_PERCENT = 300;

        public static void Load(string mechanicsJson)
        {
            var o = Json.Parse(mechanicsJson);
            var fields = typeof(Mech).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            foreach (var f in fields)
            {
                if (f.IsLiteral || f.Name == "Loaded") continue;
                if (!((Dictionary<string, object>)o).TryGetValue(f.Name, out var v) || v == null) continue;
                if (f.FieldType == typeof(double)) f.SetValue(null, (double)v);
                else if (f.FieldType == typeof(TimingSpec)) f.SetValue(null, TimingSpec.From(v));
                else if (f.FieldType == typeof(double[]))
                {
                    var list = (List<object>)v;
                    var arr = new double[list.Count];
                    for (int i = 0; i < arr.Length; i++) arr[i] = (double)list[i];
                    f.SetValue(null, arr);
                }
            }
            Loaded = true;
        }
    }
}
