// =============================================================================
// MoveInputs.cs - the buttons a player presses to do a move, as input frames:
// what the VFX arena's real tests play (Runtime/Arena/VfxArena.Tests.cs) and what
// MoveChecks plays to make sure each one starts that move, for every fighter.
// Standing on the floor, facing the way they're going to hit (dir).
// =============================================================================
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public static class MoveInputs
    {
        // Every move there's a recipe for (a fighter has the ones in their data).
        public static readonly string[] Moves =
        {
            "jab1", "jab", "ftilt", "utilt", "dtilt", "dashAttack", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair",
            "nspecial", "sspecial", "uspecial", "dspecial", "grab", "pummel", "fthrow", "bthrow", "uthrow", "dthrow",
        };

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        static void Add(List<InputFrame> to, InputFrame f, int n = 1)
        {
            for (int i = 0; i < n; i++) to.Add(f);
        }

        // A move that needs something first, so its buttons alone do nothing (as Actions.DoSpecial has it): the crewmate's
        // copy (an ability that hit him), the Lego man's crafting and bricks (studs).
        public static bool NeedsSomethingFirst(CharacterDef def, string move)
        {
            var m = def.Move(move);
            return m != null && (m.mimic || m.craft > 0 || (def.studs != null && m.events.Exists(e => e.t == "blockAuto")));
        }

        // How far apart to stand for `move` to land on `target`: its hitboxes' reach (a dash attack: plus the dash; an
        // aerial: a little less, they're rising; a shot or a box-less special: 40), a little in, plus some of the target's
        // width. (Fighters closer than their bodies allow are pushed apart anyway.)
        public static double Reach(CharacterDef attacker, string move, CharacterDef target)
        {
            var m = attacker.Move(move);
            double r = 0;
            if (m != null) foreach (var hb in m.hitboxes) r = System.Math.Max(r, hb.x + hb.r);
            if (r <= 0) r = move.EndsWith("throw") || move == "grab" || move == "pummel" ? 14 : 40;
            if (move.EndsWith("air")) r *= 0.75;
            double half = target.ecbW > 0 ? target.ecbW * 0.5 : target.height * 0.2;
            double d = r * 0.8 + half * 0.5 + (move == "dashAttack" ? 18 : 0);
            return System.Math.Max(6, System.Math.Min(80, d));
        }

        // The inputs for `move` added to `to`. hold: the button that charges it (Attack for a smash, Special for a special),
        // 0 when holding doesn't charge it. False if there's no recipe for that move.
        public static bool For(string move, int dir, List<InputFrame> to, out int hold)
        {
            hold = 0;
            switch (move)
            {
                case "jab": case "jab1": Add(to, I(0, 0, Btn.Attack)); return true;
                case "ftilt": Add(to, I(0.6 * dir, 0, Btn.Attack)); return true;
                case "utilt": Add(to, I(0, 0.6, Btn.Attack)); return true;
                case "dtilt": Add(to, I(0, -0.6)); Add(to, I(0, -0.6, Btn.Attack)); return true;
                case "dashAttack": Add(to, I(dir, 0), 8); Add(to, I(dir, 0, Btn.Attack)); return true;
                // a smash: Attack and Special together with the stick (Smash's A+B smash), held to charge
                case "fsmash": Add(to, I(0.9 * dir, 0, Btn.Attack | Btn.Special)); hold = Btn.Attack; return true;
                case "usmash": Add(to, I(0, 0.9, Btn.Attack | Btn.Special)); hold = Btn.Attack; return true;
                case "dsmash": Add(to, I(0, -0.9, Btn.Attack | Btn.Special)); hold = Btn.Attack; return true;
                case "nair": case "fair": case "bair": case "uair": case "dair":
                    Add(to, I(0, 0, Btn.Jump)); // a short hop (let go in the jump squat), then the aerial on the way up
                    Add(to, I(), 5);
                    Add(to, move == "nair" ? I(0, 0, Btn.Attack) : move == "fair" ? I(0.6 * dir, 0, Btn.Attack) : move == "bair" ? I(-0.6 * dir, 0, Btn.Attack)
                            : move == "uair" ? I(0, 0.6, Btn.Attack) : I(0, -0.6, Btn.Attack));
                    return true;
                case "nspecial": Add(to, I(0, 0, Btn.Special)); hold = Btn.Special; return true;
                case "sspecial": Add(to, I(0.8 * dir, 0, Btn.Special)); hold = Btn.Special; return true;
                case "uspecial": Add(to, I(0, 0.8, Btn.Special)); hold = Btn.Special; return true;
                case "dspecial": Add(to, I(0, -0.8, Btn.Special)); hold = Btn.Special; return true;
                case "grab": Add(to, I(0, 0, Btn.Grab)); return true;
                // once the grab has them (a tether reels them in first): a few pummels, or the stick held the throw's way
                case "pummel":
                    Add(to, I(0, 0, Btn.Grab));
                    Add(to, I(), 8);
                    for (int i = 0; i < 16; i++) { Add(to, I(0, 0, Btn.Attack)); Add(to, I()); }
                    return true;
                case "fthrow": case "bthrow": case "uthrow": case "dthrow":
                    Add(to, I(0, 0, Btn.Grab));
                    Add(to, I(), 8);
                    Add(to, move == "fthrow" ? I(dir, 0) : move == "bthrow" ? I(-dir, 0) : move == "uthrow" ? I(0, 1) : I(0, -1), 30);
                    return true;
            }
            return false;
        }
    }
}
