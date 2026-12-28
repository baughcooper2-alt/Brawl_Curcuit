// =============================================================================
// FirstLesson.cs - the first lesson: how to move, fight, defend, get back and win, one thing at a time, against a dummy that
// stands still. A step is done by doing it (never by a timer), a short pause says so, then the next is set up. Falling off or
// losing never ends it. The words and buttons are the screen's (Runtime/UI/GameUI.Lesson.cs). Checked by LessonChecks.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public class FirstLesson : ModeRun
    {
        public static readonly string[] Steps = { "move", "jump", "attack", "smash", "special", "shield", "dodge", "grab", "recover", "super", "ko" };
        const int PraiseFrames = 55;     // the pause after a step that's done
        const double KoPercent = 130;

        public readonly TrainingLab lab = new TrainingLab(); // (its own: TRAINING's settings are left alone)
        public int step;                 // where it is in Steps; Steps.Length when it's over
        public int count;                // how much of the step is done, of Need
        public int praise;               // > 0: the step was just done, frames left of the pause
        public bool Over => step >= Steps.Length;
        public string Step => Over ? null : Steps[step];

        double lastX;
        bool wasSpecial, place;          // `place`: put them where the step starts, once everyone can be

        public int Need => Step switch
        {
            "move" => 100, "attack" => 3, "special" => 2, "shield" => 40, _ => 1,
        };

        public override void Setup(WorldConfig cfg)
        {
            cfg.endless = cfg.skipCountdown = true;
            cfg.hazards = false;
            cfg.items = 0;
            cfg.surge = cfg.supers = true;
            cfg.surgeRate = cfg.launchRate = 1;
            cfg.timeBattle = false;
            cfg.timeLimit = 0;
        }

        public override bool Quick => true;

        public override void Begin(SimWorld w)
        {
            step = count = praise = 0;
            lastX = w.fighters[0].x;
            wasSpecial = place = false;
        }

        // Past this step (the player asked to).
        public void Skip(SimWorld w)
        {
            if (Over) return;
            if (praise > 0) { praise = 1; return; }
            Next(w);
        }

        void Next(SimWorld w)
        {
            step++;
            count = praise = 0;
            wasSpecial = true; // (one still going doesn't count for the step after)
            string s = Step;
            if (s == "recover" || Steps[step - 1] == "recover" || s == "ko") place = true;
        }

        public override void OnTick(SimWorld w)
        {
            if (Over || w.phase != "playing") return;
            var you = w.fighters[0];
            var foe = w.fighters[1];
            double moved = Math.Abs(you.x - lastX);
            lastX = you.x;
            if (praise > 0)
            {
                if (--praise == 0) Next(w);
                return;
            }
            if (place && Free(you) && Free(foe))
            {
                place = false;
                lab.spot = Step == "recover" ? "recover" : "centre";
                lab.Reset(w);
                lastX = you.x;
                return;
            }
            switch (Step)
            {
                case "move": if (you.grounded && moved < 12) Add(moved); break;
                case "jump": if (Saw(w, "djump", 0)) Add(1); break;
                case "attack": count += Hits(w, m => true); break;
                case "smash": count += Hits(w, m => m != null && m.EndsWith("smash")); break;
                case "special":
                    bool now = you.state == FState.SPECIAL;
                    if (now && !wasSpecial) Add(1);
                    wasSpecial = now;
                    break;
                case "shield": if (you.state == FState.SHIELD) Add(1); break;
                case "dodge": if (you.state == FState.ROLL || you.state == FState.SPOT_DODGE || you.state == FState.AIR_DODGE) Add(1); break;
                case "grab": if (you.state == FState.THROW) Add(1); break;
                case "recover":
                    if (you.state == FState.KO || you.state == FState.RESPAWN) place = true; // (again from out there)
                    else if (!place && (you.state == FState.LEDGE_HANG || you.grounded && you.IsActive)) Add(1);
                    break;
                case "super":
                    double bar = Bar * (GameData.Character(you).supers?.super1 == null ? 2 : 1); // (Cairn's cheapest takes two)
                    if (you.IsActive && you.surge < bar) you.surge = bar;
                    if (Saw(w, "super", 0) || Saw(w, "breaker", 0)) Add(1);
                    break;
                case "ko":
                    if (foe.IsActive && foe.percent < KoPercent) w.SetPercent(foe.port, KoPercent);
                    if (Saw(w, "ko", foe.port)) Add(1);
                    break;
            }
            if (count >= Need) praise = PraiseFrames;
        }

        const double Bar = 34; // (one bar of the meter's three, and a hair)
        double part;           // what's walked, under one whole
        void Add(double by)
        {
            part += by;
            int whole = (int)part;
            part -= whole;
            count = Math.Min(Need, count + whole);
        }

        static bool Free(Fighter f) => f.IsActive && f.state != FState.KO && f.state != FState.RESPAWN && f.hitlag <= 0;

        static bool Saw(SimWorld w, string type, int port)
        {
            foreach (var e in w.events) if (e.type == type && e.port == port) return true;
            return false;
        }

        static int Hits(SimWorld w, Func<string, bool> with)
        {
            int n = 0;
            foreach (var e in w.events)
                if (e.type == "hit" && e.attacker == 0 && e.port != 0 && e.dmg > 0 && with(w.fighters[0].move)) n++;
            return n;
        }
    }
}
