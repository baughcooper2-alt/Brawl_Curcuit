// =============================================================================
// HomeRun.cs - HOME-RUN: ten seconds to rough up the punching bag on the launch pad, then one hit to send it down the field.
//
//   hit   the clock runs. Glass at both ends of the pad keeps the bag in, unless it hits the right one hard enough (Break) to
//         go straight through: that's the hit that counts. When the clock runs out the right one comes down for whatever the bag
//         still has in it, and the player can't move any more.
//   fly   the bag sails by rules of its own (a long arc, then bounces and a roll): the engine's launches are made for a stage.
//   done  it has stopped. Metres says how far; a moment later the match is over.
//
// The field itself is only drawn (the stage's model): the engine knows the pad and nothing else.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public sealed class HomeRun : ModeRun
    {
        public const string StageId = "homerun", Bag = "bag";
        public const int Clock = 10 * 60;                 // ticks to hit it
        public const double Wall = 58, FieldY = -30;      // the glass, each side of the middle; the field's height
        public const double Break = 3.6;                  // this fast (units a tick) into the right glass: through it
        public const double Unit = 6;                     // units a metre
        public const double Gate = 700 * Unit;            // the field's far end: it stops there
        public static readonly double[] Medals = { 40, 100, 180 }; // bronze, silver, gold (metres)

        public string phase = "hit";
        public int left = Clock, since;                   // ticks left to hit it; ticks since this phase began
        public double vx, vy, best;                       // the bag's flight; best: the player's own record, to beat (the view's line)
        public int bounces;
        public double X { get; private set; }             // where the bag is, past the glass (units)
        public double Metres => Math.Max(0, Math.Round(X / Unit, 1));
        public int Medal => MedalFor(Metres);
        public static int MedalFor(double metres) { int m = 0; foreach (var d in Medals) if (metres >= d) m++; return m; } // 0 none .. 3 gold
        public bool broke;                                // the right glass is gone
        public override bool Quick => true;
        public override bool OwnEnd => true;

        public override void Setup(WorldConfig cfg)
        {
            cfg.stageId = StageId;
            cfg.endless = true;
            cfg.hazards = false;
            cfg.items = 0;
            cfg.surge = cfg.supers = true;
            cfg.layout = "";
            phase = "hit";
            left = Clock;
            since = bounces = 0;
            X = 0;
            broke = false;
        }

        public override void Inputs(SimWorld w, IList<InputFrame> inputs)
        {
            // (the bag never does a thing; out of time, nor does the player)
            for (int i = phase == "hit" && left > 0 ? 1 : 0; i < inputs.Count; i++) inputs[i] = new InputFrame();
        }

        public override void OnTick(SimWorld w)
        {
            var you = w.fighters[0];
            var bag = w.fighters[1];
            if (broke && phase == "done") // (it lies where it stopped: there's no floor out there but this)
            {
                bag.x = Wall + X;
                bag.y = FieldY;
                bag.kbx = bag.kby = bag.vx = bag.vy = 0;
                bag.hitstun = 30;
            }
            if (w.phase != "playing" || w.breakerBy >= 0) return; // (a cutscene costs no time)
            since++;
            // off the pad: straight back on it, for the time it took
            if (you.y < FieldY + 4 && you.IsActive) Back(you);
            if (phase == "hit") Hit(w, bag);
            else if (phase == "fly") Fly(w, bag);
            else if (since > 70) w.Finish(0);
        }

        void Go(string to) { phase = to; since = 0; }

        static void Back(Fighter f)
        {
            f.x = f.prevX = -30;
            f.y = f.prevY = 26;
            f.vx = f.vy = f.kbx = f.kby = 0;
            f.EnterStateDeferred(FState.AIR);
            f.RefreshAirResources();
        }

        void Hit(SimWorld w, Fighter bag)
        {
            if (left > 0 && --left == 0) { w.Note(new SimEvent { type = "bagTime" }); since = 0; }
            double sx = bag.kbx + bag.vx, sy = bag.kby + bag.vy;
            if (bag.x < -Wall && sx < 0) Bounce(w, bag, -Wall);
            else if (bag.x > Wall && sx > 0)
            {
                if (Math.Sqrt(sx * sx + sy * sy) >= Break || left == 0)
                {
                    broke = true;
                    vx = Math.Max(1.2, sx) * 1.1;
                    vy = Math.Max(1.0, sy) * 1.1;
                    w.Note(new SimEvent { type = "bagAway", port = bag.port, x = bag.x, y = bag.y + 10, kb = sx * 30 });
                    Go("fly");
                    return;
                }
                Bounce(w, bag, Wall);
            }
            // (nor over the top of the glass)
            if (bag.y > 150 && bag.kby > 0) bag.kby = 0;
            // out of time: whatever it still does in a second and a half
            if (left == 0 && since > 90 && bag.hitlag <= 0) Go("done");
        }

        static void Bounce(SimWorld w, Fighter bag, double x)
        {
            bag.x = x;
            bag.kbx *= -0.55;
            bag.vx *= -0.55;
            w.Note(new SimEvent { type = "bagWall", port = bag.port, x = x, y = bag.y + 10 });
        }

        void Fly(SimWorld w, Fighter bag)
        {
            bag.kbx = bag.kby = bag.vx = bag.vy = 0;
            bag.hitlag = 0;
            bag.hitstun = 30; // (tumbling, whatever the engine would have it do)
            bag.x = Wall + X;
            double y = since == 1 ? bag.y : flyY;
            X += vx;
            if (X >= Gate) { X = Gate; vx = 0; w.Note(new SimEvent { type = "bagWall", port = bag.port, x = Wall + X, y = y + 10 }); }
            vy -= 0.105;
            y += vy;
            if (y <= FieldY)
            {
                y = FieldY;
                if (vy < -0.55 && bounces < 7)
                {
                    bounces++;
                    w.Note(new SimEvent { type = "bagBounce", port = bag.port, x = Wall + X, y = y, kb = -vy * 30 });
                    vy *= -0.46;
                    vx *= 0.7;
                }
                else { vy = 0; vx *= 0.955; }
            }
            flyY = y;
            bag.x = Wall + X;
            bag.y = y;
            if (vx < 0.04 && y <= FieldY) { vx = 0; Go("done"); w.Note(new SimEvent { type = "bagStop", port = bag.port, x = bag.x, y = y }); }
        }
        double flyY;
    }
}
