// =============================================================================
// VfxArena.Tests.cs - the arena's REAL tests: your fighter (and, for the shield
// tests, the dummy) driven by scripted inputs through the real combat system, so
// every hit, shield hit, parry, charge and movement effect is the game's own,
// with its damage, knockback, hitstop and sound. GameLoop.Poll plays a port's
// script instead of its controller / CPU, one input a tick (pausing and stepping
// hold it too); when it ends, the controls are yours again.
//   * Attacks: LIGHT (a jab), MEDIUM (forward tilt), HEAVY (forward smash,
//     uncharged), SMASH (forward smash held at the HOLD AT level), or any move
//     with a recipe (Sim/Ai/MoveInputs: the buttons a player would press). STEP IN first puts
//     the two of you the move's reach apart, facing each other (SimWorld.DevPlace).
//   * On the shield: the dummy holds its shield while you attack (SHIELD HIT), has
//     it nearly gone as the blow lands (SHIELD BREAK: it shatters and the dummy is
//     left dizzy), or lets go of it just before the blow (PARRY).
//   * Movement: jump, dash (and the skid after it), spot dodge, roll, air dodge, a
//     landing.
//   * The dummy: frozen, dizzy, poisoned (SimWorld.DevStatus: as the attacks that
//     cause them do it), its damage.
//   * CHARGE: START CHARGE starts the charge move and holds it at the HOLD AT level
//     (SimWorld.DevHoldCharge; the slider moves it live) until RELEASE (it lands at
//     that charge) or CANCEL (they just stand).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Arena
{
    public partial class VfxArena
    {
        // A run of inputs for one port, one a tick (before each: what `at` holds for its frame, then eachTick).
        class Script
        {
            public readonly List<InputFrame> frames = new List<InputFrame>();
            public readonly Dictionary<int, Action> at = new Dictionary<int, Action>();
            public Action eachTick;
            public bool holdLast; // the last input goes on until the script is replaced (a charge being held)
            public int next;
            public int Count => frames.Count;

            public void Add(InputFrame f, int n = 1)
            {
                for (int i = 0; i < n; i++) frames.Add(f);
            }
        }

        readonly Script[] scripts = new Script[2];

        // GameLoop.Poll: this port's scripted input for this tick, if a script is running for it.
        public bool Scripted(int port, out InputFrame input)
        {
            input = InputFrame.Neutral;
            if (port < 0 || port >= scripts.Length || scripts[port] == null) return false;
            var s = scripts[port];
            if (s.at.TryGetValue(s.next, out var act)) act();
            s.eachTick?.Invoke();
            if (s.Count > 0) input = s.frames[Math.Min(s.next, s.Count - 1)];
            s.next++;
            if (s.next >= s.Count && !s.holdLast) scripts[port] = null;
            return true;
        }

        public bool Busy => scripts[You] != null || scripts[Dummy] != null;

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        // --- Moves ----------------------------------------------------------------------------------------------------------
        public string testMove = "ftilt", chargeMove = "fsmash";
        public float chargeLevel = 1;  // HOLD AT (0..1 of the full charge)
        public bool stepIn = true;     // the two of you placed the move's reach apart first
        public string lastReal = "";   // the readout: what your last real hit did
        public bool repeatMove;        // the Move Lab's REPEAT: your fighter does testMove again each time the last one's done

        public string repeatState;     // the Move Lab's STANCE: your fighter keeps going into this pose (null: off)
        int stateDir = 1;

        // REPEAT (from Update): a new go as soon as the last script is over.
        void RepeatTick()
        {
            if (game.world == null || Busy || game.mode != GameLoop.Mode.Match) return;
            if (repeatState != null) { StateScript(repeatState); return; }
            if (repeatMove) Attack(testMove);
        }

        // Your fighter in a pose: standing, walking / running back and forth (so they stay put), crouching, jumping, shielding.
        void StateScript(string state)
        {
            var s = new Script();
            stateDir = -stateDir;
            switch (state)
            {
                case "walk": s.Add(I(0.45 * stateDir, 0), 70); break;
                case "run": case "dash": case "skid": case "runStart": case "runTurn": s.Add(I(stateDir, 0), 40); s.Add(I(), 16); break;
                case "crouch": case "crouchDown": s.Add(I(0, -1), 70); s.Add(I(), 12); break;
                case "jumpSquat": case "air": case "airArc": case "fall": case "land": s.Add(I(0, 0, Btn.Jump), 10); s.Add(I(), 55); break;
                case "djump": s.Add(I(0, 0, Btn.Jump), 10); s.Add(I(), 14); s.Add(I(0, 0, Btn.Jump), 4); s.Add(I(), 60); break;
                case "shield": case "shieldHit": s.Add(I(0, 0, Btn.Shield), 70); s.Add(I(), 12); break;
                default: s.Add(I(), 60); break; // standing (idle) and anything else: stand still
            }
            scripts[You] = s;
        }

        // Your fighter's moves the arena can do (the ones with a recipe, MoveInputs, that they have), and the ones that charge.
        public List<string> Moves()
        {
            var def = GameData.Character(fighter);
            var list = new List<string>();
            foreach (var id in MoveInputs.Moves)
                if (def.Move(id) != null && !(id == "jab" && list.Contains("jab1"))) list.Add(id);
            return list;
        }

        public List<string> ChargeMoves()
        {
            var def = GameData.Character(fighter);
            return Moves().FindAll(id => def.Move(id).HasCharge);
        }

        public void CycleMove(bool charge, int dir)
        {
            var list = charge ? ChargeMoves() : Moves();
            if (list.Count == 0) return;
            int i = list.IndexOf(charge ? chargeMove : testMove);
            string id = list[((i + dir) % list.Count + list.Count) % list.Count];
            if (charge) chargeMove = id;
            else testMove = id;
        }

        // A move that's gone (another fighter picked): the first one they have.
        void KeepMovesValid()
        {
            var moves = Moves();
            if (moves.Count > 0 && !moves.Contains(testMove)) testMove = moves.Contains("ftilt") ? "ftilt" : moves[0];
            var charges = ChargeMoves();
            if (charges.Count > 0 && !charges.Contains(chargeMove)) chargeMove = charges[0];
        }

        static bool Recipe(string move, int dir, Script s, out int hold) => MoveInputs.For(move, dir, s.frames, out hold);

        double Reach(string move) => MoveInputs.Reach(GameData.Character(fighter), move, GameData.Character(dummy));

        // The two of you `dist` apart on the floor, facing each other: the dummy where it stands (else the middle), you on
        // the side you were on (the other if there's no room). Your facing (the way the dummy is), 0 if they couldn't be placed.
        int StepIn(double dist)
        {
            var w = game.world;
            var you = w.fighters[You];
            var t = w.fighters[Dummy];
            var floors = w.Stage.surfaces;
            int fi = floors.FindIndex(s => s.solid && t.x >= s.x1 && t.x <= s.x2);
            if (fi < 0) fi = floors.FindIndex(s => s.solid);
            if (fi < 0) return 0;
            var floor = floors[fi];
            double tx = Math.Max(floor.x1 + 8, Math.Min(floor.x2 - 8, t.grounded ? t.x : (floor.x1 + floor.x2) / 2));
            int side = you.x <= t.x ? -1 : 1;
            bool Fits(double x) => x >= floor.x1 + 4 && x <= floor.x2 - 4;
            if (!Fits(tx + side * dist)) side = -side;
            if (!Fits(tx + side * dist)) tx = (floor.x1 + floor.x2) / 2;
            if (!w.DevPlace(Dummy, tx, side) || !w.DevPlace(You, tx + side * dist, -side)) return 0;
            return -side;
        }

        int Facing()
        {
            var w = game.world;
            return w.fighters[You].x <= w.fighters[Dummy].x ? 1 : -1;
        }

        int FirstHit(string move)
        {
            var m = GameData.Character(fighter).Move(move);
            int first = int.MaxValue;
            if (m != null) foreach (var hb in m.hitboxes) first = Math.Min(first, hb.start);
            return first == int.MaxValue ? 10 : first;
        }

        // Starts your part of a test: stepped in for `move` (or not), settled, then the move's buttons.
        Script Begin(string move, out int dir)
        {
            var s = new Script();
            dir = stepIn ? StepIn(Reach(move)) : Facing();
            if (dir == 0) dir = Facing();
            s.Add(I(), 2); // (the placing takes hold)
            return s;
        }

        // --- Attacks ---------------------------------------------------------------------------------------------------------
        // A move done for real; charge: held at that level first (a smash), else as pressed.
        public void Attack(string move, float? charge = null)
        {
            if (game.world == null) return;
            var s = Begin(move, out int dir);
            if (!Recipe(move, dir, s, out int hold)) { status = GameData.Character(fighter).name + " has no " + move; return; }
            if (MoveInputs.NeedsSomethingFirst(GameData.Character(fighter), move)) status = move + " needs something first (it may do nothing)";
            if (charge.HasValue && hold != 0)
            {
                var m = GameData.Character(fighter).Move(move);
                s.Add(I(0, 0, hold), Math.Max(0, m?.chargeFrame ?? 0) + 30);
                var w = game.world;
                float level = charge.Value;
                s.eachTick = () => { if (w.fighters[You].charging) w.DevHoldCharge(You, level); };
            }
            s.Add(I(), 70);
            scripts[You] = s;
            if (!MoveInputs.NeedsSomethingFirst(GameData.Character(fighter), move)) status = "Real: " + move + (charge.HasValue ? $" charged {charge.Value * 100:0}%" : "");
        }

        public void Light() => Attack(Moves().Contains("jab1") ? "jab1" : "jab");
        public void Medium() => Attack("ftilt");
        public void Heavy() => Attack("fsmash");
        public void Smash() => Attack("fsmash", chargeLevel);

        // On the dummy's shield: "hit" (it holds it), "break" (nearly gone as the blow lands), "parry" (let go just before).
        public void ShieldTest(string kind)
        {
            if (game.world == null) return;
            string move = kind == "break" && Moves().Contains("fsmash") ? "fsmash" : testMove;
            var you = Begin(move, out int dir);
            you.Add(I(), 10); // (its shield goes up first)
            int start = you.Count;
            if (!Recipe(move, dir, you, out _)) return;
            you.Add(I(), 70);
            int hitAt = start + 1 + FirstHit(move); // (about the tick its first hitbox is out)
            var dum = new Script();
            var w = game.world;
            if (kind == "break") dum.at[Math.Max(0, hitAt - 1)] = () => w.DevSetShield(Dummy, 1); // (not sooner: holding it drains it)
            dum.Add(I(0, 0, Btn.Shield), kind == "parry" ? Math.Max(4, hitAt - 2) : hitAt + 40);
            dum.Add(I(), 30);
            scripts[You] = you;
            scripts[Dummy] = dum;
            status = "Real: " + move + " on the dummy's shield" + (kind == "break" ? " (nearly gone)" : kind == "parry" ? " (it parries)" : "");
        }

        // jump, dash, dodge (spot dodge), roll, airdodge, land (a full hop and a fast fall).
        public void Movement(string kind)
        {
            if (game.world == null) return;
            var s = new Script();
            int dir = Facing();
            switch (kind)
            {
                case "jump": s.Add(I(0, 0, Btn.Jump), 10); s.Add(I(), 60); break;
                case "dash": s.Add(I(dir, 0), 14); s.Add(I(), 40); break;
                case "dodge": s.Add(I(0, 0, Btn.Shield), 3); s.Add(I(0, -1, Btn.Shield)); s.Add(I(), 40); break;
                case "roll": s.Add(I(0, 0, Btn.Shield), 3); s.Add(I(dir, 0, Btn.Shield)); s.Add(I(), 40); break;
                case "airdodge": s.Add(I(0, 0, Btn.Jump), 10); s.Add(I(), 6); s.Add(I(0, 0, Btn.Shield)); s.Add(I(), 70); break;
                case "land": s.Add(I(0, 0, Btn.Jump), 10); s.Add(I(), 22); s.Add(I(0, -1), 2); s.Add(I(), 60); break;
                default: return;
            }
            scripts[You] = s;
            status = "Real: " + kind;
        }

        // --- The dummy ------------------------------------------------------------------------------------------------------
        public void DummyStatus(string kind)
        {
            game.world?.DevStatus(Dummy, kind, kind == "poison" ? 300 : kind == "freeze" ? 120 : 150, You);
            status = "Dummy: " + kind;
        }

        public double DummyPercent => game.world != null && game.world.fighters.Count > Dummy ? game.world.fighters[Dummy].percent : 0;
        public void SetDummyPercent(double pct) => game.DevSetPercent(Dummy, Math.Max(0, Math.Min(999, pct)));

        // --- Charge ---------------------------------------------------------------------------------------------------------
        public bool HoldingCharge => scripts[You] != null && scripts[You].holdLast;
        public double ChargeNow => game.world?.DevChargeFraction(You) ?? -1;

        public void StartCharge()
        {
            if (game.world == null) return;
            var s = Begin(chargeMove, out int dir);
            if (!Recipe(chargeMove, dir, s, out int hold) || hold == 0) { status = chargeMove + " doesn't charge by holding"; return; }
            s.Add(I(0, 0, hold)); // held from here on (the last input repeats) ...
            s.holdLast = true;
            var w = game.world;
            s.eachTick = () => { if (w.fighters[You].charging) w.DevHoldCharge(You, chargeLevel); }; // ... at the HOLD AT level
            scripts[You] = s;
            status = "Charging " + chargeMove + " (RELEASE lets it go)";
        }

        public void ReleaseCharge()
        {
            if (!HoldingCharge) return;
            var s = new Script();
            s.Add(I(), 70);
            scripts[You] = s;
            status = $"Released {chargeMove} at {Math.Max(0, ChargeNow) * 100:0}%";
        }

        public void CancelCharge()
        {
            var w = game.world;
            if (w == null || !HoldingCharge) return;
            scripts[You] = null;
            var f = w.fighters[You];
            w.DevPlace(You, f.x, f.facing);
            status = "Charge cancelled";
        }

        // --- What your real hits did (GameLoop.Tick, after CombatFeel has measured them) -------------------------------------
        public void OnTick(SimWorld w)
        {
            foreach (var e in w.events)
            {
                if ((e.type == "hit" || e.type == "shieldHit") && e.attacker == You && CombatFeel.Info(e, out var info))
                    lastReal = $"{(e.type == "hit" ? "hit" : "shield hit")}: {e.move} {e.dmg:0.0}% kb {e.kb:0} at {e.angle:0}° · power {info.power:0.00} tier {info.tier}"
                               + $"{(info.crit ? " crit" : "")}{(info.launched ? " launch" : "")} · hitstop {e.hitlag} f · style {info.fx?.spark ?? "default"}"
                               + (info.fx?.preset != null ? " · preset " + info.fx.preset : "");
                else if (e.type == "parry" && e.port == Dummy) lastReal = "parried by the dummy";
                else if (e.type == "shieldBreak" && e.port == Dummy) lastReal = "the dummy's shield broke";
            }
        }
    }
}
