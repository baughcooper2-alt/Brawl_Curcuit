// =============================================================================
// MotionRuns.cs - the Frame Lab recorder's scripted input runs (the motion plan's Phase 0.3): six short pieces of play
// that show off the movement and hit animations, played the same way every time so a change to a clip or a blend can be
// compared frame by frame (Runtime/MotionRecorder.cs records them to PNGs in a training match; Tests/Editor/
// TrainingChecks.cs plays them in the sim for every fighter and checks each one gets where it means to).
//   dashdance     a dash, flicked back and forth inside the initial dash
//   jab3          the jab chain, Attack tapped
//   runturnskid   a run, turned round (the run turn), then let go (the skid)
//   shorthopfair  a short hop forward air, into the landing
//   hittech       the dummy hit by your forward smash into tumble, teching as it lands (the dummy is recorded)
//   ledgegetup    dropped by the right ledge: the catch, the hang, the getup
// Each run steps on conditions (a state reached, back on the floor), not fixed frame counts, so knockback and drift
// can't throw its timing off. You are port `you`, the dummy port `dummy` (still unless the run moves it).
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public sealed class MotionRun
    {
        public static readonly string[] Ids = { "dashdance", "jab3", "runturnskid", "shorthopfair", "hittech", "ledgegetup" };
        // The full survey (Shift+F7): the six runs, the basic states, then every move the fighter has a recipe for.
        public static readonly string[] States = { "walk", "crouch", "shield", "roll", "spotdodge", "fullhop", "djump", "airdodge" };
        public static List<string> Survey(CharacterDef def)
        {
            var all = new List<string>(Ids);
            all.AddRange(States);
            foreach (var m in MoveInputs.Moves)
                if (m != "jab1" && def.Move(m) != null && !MoveInputs.NeedsSomethingFirst(def, m)) all.Add("move:" + m);
            return all;
        }
        bool IsMove => id.StartsWith("move:");
        bool IsState => Array.IndexOf(States, id) >= 0;

        public readonly string id;
        public readonly int you, dummy;
        public int Subject => id == "hittech" ? dummy : you; // (whose motion the run is about)
        public int t;                                        // ticks played
        public string failure;                               // why it didn't get there (null while fine)
        public readonly List<string> log = new List<string>(); // the subject's states as they came: "t12 DASH", "t30 ATTACK jab2"
        public bool Done => tail == 0 || failure != null;

        const int Tail = 30;   // ticks played on once the run has got where it was going
        int phase, phaseAt, tail = -1, lastFrame = int.MaxValue;
        FState lastState = (FState)(-1);
        string lastMv, seenMove; // (the subject's move last tick; the last move it did, for the jab chain)
        double floorY;
        bool pressed;
        string pressInfo;
        readonly List<InputFrame> queue = new List<InputFrame>();

        public MotionRun(string id, int you, int dummy)
        {
            this.id = id;
            this.you = you;
            this.dummy = dummy;
        }

        const double HitPercent = 15; // (hittech: the dummy's damage: the smash launches it into tumble, low enough to land in hitstun)

        public int MaxTicks => id switch { "hittech" => 300, "ledgegetup" => 220, _ => IsMove ? 200 : 180 };

        // The floor's two ends (the main stage's ledges), for placing: false if the stage has no ledge on both sides.
        static bool Floor(SimWorld w, out double left, out double right, out Ledge rightLedge)
        {
            left = double.MaxValue; right = double.MinValue; rightLedge = null;
            foreach (var L in w.Stage.ledges)
            {
                if (L.solidIndex != 0) continue;
                if (L.side < 0) left = Math.Min(left, L.x);
                else if (rightLedge == null || L.x > rightLedge.x) { rightLedge = L; right = L.x; }
            }
            return rightLedge != null && left < right;
        }

        // Everyone where the run starts (after the training reset): false (with failure set) if this stage can't host it.
        public bool Setup(SimWorld w)
        {
            if (!Floor(w, out double left, out double right, out var edge)) { failure = "no stage with a ledge on both sides"; return false; }
            double span = right - left;
            var me = w.fighters[you];
            var defMe = GameData.Character(me);
            bool ok;
            switch (id)
            {
                case "hittech":
                    {
                        double x = left + span * 0.35;
                        var defD = GameData.Character(w.fighters[dummy]);
                        ok = w.DevPlace(you, x, 1) && w.DevPlace(dummy, x + MoveInputs.Reach(defMe, "fsmash", defD), -1);
                        w.SetPercent(dummy, HitPercent);
                        break;
                    }
                case var m when m.StartsWith("move:"):
                    {
                        double x = left + span * 0.35;
                        var defD = GameData.Character(w.fighters[dummy]);
                        ok = w.DevPlace(you, x, 1) && w.DevPlace(dummy, x + MoveInputs.Reach(defMe, m.Substring(5), defD), -1);
                        break;
                    }
                case "ledgegetup":
                    ok = w.DevPlace(dummy, left + span * 0.25, 1)
                         && w.DevPlaceAir(you, edge.x + edge.side * defMe.ledgeHangX, edge.y - defMe.ledgeHangY + 6, -edge.side);
                    break;
                default: // the movement runs: room ahead (to the right), the dummy out of the way behind
                    ok = w.DevPlace(you, left + span * 0.3, 1) && w.DevPlace(dummy, left + Math.Min(24, span * 0.05), 1);
                    break;
            }
            if (!ok) { failure = "couldn't place the fighters"; return false; }
            floorY = w.fighters[dummy].y;
            return true;
        }

        void Next() { phase++; phaseAt = t; }
        void End() { if (tail < 0) tail = Tail; }

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        // This tick's inputs for you and the dummy (call once a tick, before the world steps).
        public void Inputs(SimWorld w, InputFrame[] inp)
        {
            var me = w.fighters[you];
            var dm = w.fighters[dummy];
            var def = GameData.Character(me);
            int pt = t - phaseAt;
            InputFrame mine = InputFrame.Neutral, his = InputFrame.Neutral;
            if (tail >= 0) { /* the run's over: everyone still while the tail plays */ }
            else if (phase == 0) { if (pt >= 12) Next(); } // (settle first)
            else switch (id)
            {
                case "dashdance":
                    {
                        int period = Math.Max(3, def.dashFrames * 2 / 3), flicks = 6;
                        if (pt < period * flicks) mine = I((pt / period) % 2 == 0 ? 1 : -1);
                        else if (me.state == FState.IDLE || pt > period * flicks + 40) End();
                        break;
                    }
                case "jab3":
                    {
                        bool third = seenMove == LastJab(def);
                        if (!third && pt < 60) mine = pt % 4 == 0 ? I(0, 0, Btn.Attack) : InputFrame.Neutral;
                        else if (me.state == FState.IDLE) End();
                        if (pt > 120) failure = "never got back to standing after the jabs";
                        break;
                    }
                case "runturnskid":
                    if (phase == 1) { mine = I(1); if (me.state == FState.RUN && me.stateFrame >= 18) Next(); else if (pt > 90) failure = "never ran"; }
                    else if (phase == 2) { mine = I(-1); if (me.state == FState.RUN && me.facing < 0 && me.stateFrame >= 8) Next(); else if (pt > 90) failure = "never turned round into a run"; }
                    else if (me.state == FState.IDLE) End();
                    else if (pt > 90) failure = "never stopped";
                    break;
                case "shorthopfair":
                    if (phase == 1) { queue.Clear(); MoveInputs.For("fair", 1, queue, out _); Next(); pt = 0; }
                    if (phase == 2)
                    {
                        if (pt < queue.Count) mine = queue[pt];
                        else if (me.grounded && me.state == FState.IDLE) End();
                        else if (pt > 150) failure = "never landed";
                    }
                    break;
                case "hittech":
                    if (phase == 1) { queue.Clear(); MoveInputs.For("fsmash", 1, queue, out _); Next(); pt = 0; }
                    if (phase == 2)
                    {
                        if (pt < queue.Count) mine = queue[pt];
                        // the dummy DIs down (lands sooner), and presses Shield once while still in hitstun, a few frames
                        // from the floor (inside TECH_WINDOW). (Once tumble can act, Shield is an air dodge instead.)
                        if (dm.state == FState.HITSTUN || dm.state == FState.TUMBLE) his = I(0, -1);
                        double fall = -(dm.vy + dm.kby); // (its own speed plus what's left of the launch)
                        if (!pressed && dm.state == FState.HITSTUN && dm.tumble && fall > 0 && (dm.y - floorY) / fall <= 5) { his = I(0, -1, Btn.Shield); pressed = true; pressInfo = $"pressed t{t} y{dm.y - floorY:0.0} fall{fall:0.00} hs{dm.hitstun}"; }
                        if (dm.state == FState.TECH || dm.state == FState.TECH_ROLL) Next();
                        else if (dm.state == FState.KNOCKDOWN || dm.state == FState.DOWN_WAIT) failure = "the dummy missed the tech " + (pressInfo ?? "never pressed") + $" landed t{t} hs{dm.hitstun} tumble{dm.tumble}";
                        else if (pt > 200) failure = "the dummy never came down to tech";
                    }
                    else if (phase == 3 && dm.state == FState.IDLE) End();
                    break;
                case "ledgegetup":
                    if (phase == 1) { if (me.state == FState.LEDGE_HANG && me.stateFrame >= 24) Next(); else if (pt > 120) failure = "never caught the ledge"; }
                    else if (phase == 2) { mine = I(me.facing); if (me.state == FState.LEDGE_GETUP) Next(); else if (pt > 30) failure = "the getup didn't start"; } // (toward the stage: up is a ledge jump on some presets)
                    else if (me.state == FState.IDLE && me.grounded) End();
                    else if (pt > 120) failure = "never stood up after the getup";
                    break;
            }
            if (tail < 0 && phase >= 1 && (IsMove || IsState)) mine = Survey(w, me, pt);
            if (t >= MaxTicks && failure == null && tail < 0) failure = "ran out of time";
            inp[you] = mine;
            inp[dummy] = his;
        }

        // After the world stepped: the subject's state into the log; the tail counted down.
        public void After(SimWorld w)
        {
            var f = w.fighters[Subject];
            string mv = f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL ? f.move : null;
            if (f.state != lastState || mv != lastMv || f.stateFrame < lastFrame) log.Add($"t{t} {f.state}{(mv != null ? " " + mv : "")}");
            lastState = f.state;
            lastFrame = f.stateFrame;
            lastMv = mv;
            if (mv != null) seenMove = mv;
            t++;
            if (tail > 0) tail--;
        }

        static string Entry(string line) => line.Substring(line.IndexOf(' ') + 1);
        public int Count(string entry) => log.FindAll(l => Entry(l) == entry).Count;

        // Whether the subject went through these states in this order (others between them allowed); an entry with '|'
        // matches any of its parts ("TECH|TECH_ROLL").
        public bool InOrder(params string[] entries)
        {
            int k = 0;
            foreach (var l in log)
                if (k < entries.Length && Array.IndexOf(entries[k].Split('|'), Entry(l)) >= 0) k++;
            return k == entries.Length;
        }

        // The survey's runs: a move's buttons (a charge held 20 frames), or a state's; over once standing again.
        InputFrame Survey(SimWorld w, Fighter me, int pt)
        {
            if (phase == 1)
            {
                queue.Clear();
                if (IsMove)
                {
                    MoveInputs.For(id.Substring(5), 1, queue, out int hold);
                    if (hold != 0) { var last = queue[queue.Count - 1]; for (int i = 0; i < 20; i++) queue.Add(InputFrame.Make(last.lx, last.ly, 0, 0, hold)); }
                }
                else switch (id)
                {
                    case "walk": for (int i = 0; i < 60; i++) queue.Add(I(0.45)); break;
                    case "crouch": for (int i = 0; i < 40; i++) queue.Add(I(0, -1)); break;
                    case "shield": for (int i = 0; i < 40; i++) queue.Add(I(0, 0, Btn.Shield)); break;
                    case "roll": for (int i = 0; i < 8; i++) queue.Add(I(0, 0, Btn.Shield)); queue.Add(I(1, 0, Btn.Shield)); break;
                    case "spotdodge": for (int i = 0; i < 8; i++) queue.Add(I(0, 0, Btn.Shield)); queue.Add(I(0, -1, Btn.Shield)); break;
                    case "fullhop": for (int i = 0; i < 14; i++) queue.Add(I(0, 0, Btn.Jump)); break;
                    case "djump": queue.Add(I(0, 0, Btn.Jump)); for (int i = 0; i < 16; i++) queue.Add(I()); queue.Add(I(0, 0, Btn.Jump)); break;
                    case "airdodge": for (int i = 0; i < 10; i++) queue.Add(I(0, 0, Btn.Jump)); queue.Add(I()); queue.Add(I(1, 0, Btn.Shield)); break;
                }
                Next();
                pt = 0; // (the first input goes in this tick: phaseAt is now, and the next tick's pt is 1)
            }
            if (pt < queue.Count) return queue[pt];
            if (me.grounded && me.state == FState.IDLE && pt > queue.Count + 4 && me.grabPartner < 0) End();
            else if (pt > 190) End(); // (a move that doesn't come back to standing: the recording just stops)
            return InputFrame.Neutral;
        }

        // What the run should show (TrainingChecks and the recorder's summary): null if it did, else what's missing.
        // The end of the jab chain: a third jab, or the rapid jab for whoever goes straight into it (Grudge; Finn, whose quick headbutts come right after the first).
        string lastJab = "jab3";
        bool oneJab; // (no second jab before it)
        string LastJab(CharacterDef def) // (Scourge's last is his second)
        {
            oneJab = def.Move("jab2") == null;
            return lastJab = def.Move("jab3") != null ? "jab3" : def.Move("jabRapid") != null ? "jabRapid" : def.Move("rapidJab") != null ? "rapidJab" : oneJab ? "jab3" : "jab2";
        }

        public string Verdict()
        {
            if (failure != null) return failure;
            if (tail != 0) return "didn't finish";
            switch (id)
            {
                case "dashdance": return Count("DASH") >= 3 ? null : $"{Count("DASH")} dashes, expected 3 or more";
                case "jab3": return (oneJab || lastJab == "jab2" ? InOrder("ATTACK jab1", "ATTACK " + lastJab) : InOrder("ATTACK jab1", "ATTACK jab2", "ATTACK " + lastJab)) ? null : "the jab chain didn't reach " + lastJab;
                case "runturnskid": return InOrder("RUN", "RUN_TURN", "SKID", "IDLE") ? null : "not run > run turn > skid > standing";
                case "shorthopfair": return InOrder("JUMP_SQUAT", "AIR_ATTACK fair", "LANDING") ? null : "not jump squat > forward air > landing";
                case "hittech": return InOrder("HITSTUN|TUMBLE", "TECH|TECH_ROLL", "IDLE") ? null : "not launched > tech > standing";
                case "ledgegetup": return InOrder("LEDGE_CATCH", "LEDGE_HANG", "LEDGE_GETUP", "IDLE") ? null : "not catch > hang > getup > standing";
            }
            return null;
        }
    }
}
