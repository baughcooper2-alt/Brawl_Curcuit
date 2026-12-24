// =============================================================================
// Kraken.cs - Scourge's Final Smash (CharacterDef.kraken: KrakenSpec; started by his breaker move's "kraken" event).
//
//   * He's gone off the stage: out of the fight (blackout) until it's over. The sea comes up to just under the main floor in
//     RISE frames, stays, and goes down again in the last SINK.
//   * The stick brings a tentacle down: left on the left side, right on the right, up or down a pair over the middle. One slap
//     at a time: it comes down over DOWN frames and lands (projectile `slap`, along its length: one hit each), then goes back.
//   * A rival who touches the water is caught (Fighter.seaHold): hurt while they're in it, out only by mashing, more of it the
//     more hurt they are. At `escape` percent there's no getting out: they go under.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        public const int KRAKEN_RISE = 80, KRAKEN_SINK = 60, SLAP_DOWN = 20, SLAP_ALL = 46;

        public int krakenBy = -1, krakenLeft, krakenAge;
        public int slapSide, slapAge;  // the tentacle that's out: -1 left, 1 right, 0 the middle pair; frames into it (0: none is)

        KrakenSpec Kraken => krakenBy >= 0 ? GameData.Character(fighters[krakenBy].charId).kraken : null;

        // How high the sea is now (well below everything with nobody's Kraken up).
        public double SeaY()
        {
            var k = Kraken;
            if (k == null) return -1e9;
            double top = SolidFloor().top, up = Math.Max(0, Math.Min(1, Math.Min(krakenAge / (double)KRAKEN_RISE, krakenLeft / (double)KRAKEN_SINK)));
            up = up * up * (3 - 2 * up);
            return Stage.blast.bottom + (top - k.below - Stage.blast.bottom) * up;
        }

        public void StartKraken(Fighter f, CharacterDef def)
        {
            if (def.kraken == null || krakenBy >= 0) return;
            krakenBy = f.port;
            krakenLeft = def.kraken.frames;
            krakenAge = slapAge = 0;
            var a = AnchorOf(f);
            if (a != null) a.dead = true;
            events.Add(new SimEvent { type = "kraken", port = f.port, x = f.x, y = f.y, level = krakenLeft });
        }

        void TickKraken()
        {
            if (krakenBy < 0) return;
            var f = fighters[krakenBy];
            var k = Kraken;
            if (k == null || !f.IsActive || f.state == FState.KO) { EndKraken(f, null); return; }
            krakenAge++;
            var (x1, x2, top) = SolidFloor();
            f.blackout = 3; // (out of the fight; his player still has the stick)
            f.x = f.prevX = (x1 + x2) / 2;
            f.y = f.prevY = top + 40;
            f.vx = f.vy = 0;
            f.grounded = false;
            f.groundId = -1;
            if (--krakenLeft <= 0) { EndKraken(f, k); return; }
            if (slapAge == 0 && krakenAge > KRAKEN_RISE && krakenLeft > KRAKEN_SINK)
            {
                double lx = f.input.lx, ly = f.input.ly;
                if (Math.Max(Math.Abs(lx), Math.Abs(ly)) >= 0.5)
                {
                    slapSide = Math.Abs(lx) >= Math.Abs(ly) ? SimMath.Sign(lx) : 0;
                    slapAge = 1;
                    events.Add(new SimEvent { type = "krakenReach", port = f.port, dir = slapSide, x = SlapX(0.5, x1, x2), y = top });
                }
            }
            else if (slapAge > 0)
            {
                // coming down it catches whoever's in the air under it, and lands across the floor
                for (int s = 0; s < 3; s++)
                    if (slapAge == SLAP_DOWN - 4 + 2 * s) Slap(f, k, x1, x2, top + (2 - s) * 24 + 9, s);
                if (slapAge == SLAP_DOWN) events.Add(new SimEvent { type = "krakenSlap", port = f.port, dir = slapSide, x = SlapX(0.5, x1, x2), y = top });
                if (++slapAge > SLAP_ALL) slapAge = 0;
            }
            double sea = SeaY();
            foreach (var v in fighters)
            {
                if (v.seaHold > 0 || v.team == f.team || v.player == f.player || !v.IsActive || v.state == FState.KO || v.state == FState.RESPAWN) continue;
                if (v.y > sea - 2 || v.grounded || v.ledgeId >= 0 || v.blackout > 0 || v.grabPartner >= 0 || v.hitlag > 0 || v.intangible > 0) continue;
                v.EnterStateDeferred(FState.BURIED);
                v.seaHold = 1;
                v.seaMash = 0;
                v.hitstun = 0;
                v.tumble = v.charging = false;
                v.pendingLaunch = null;
                v.kbx = v.kby = v.vx = v.vy = 0;
                v.lastHitBy = f.port;
                events.Add(new SimEvent { type = "seaCaught", port = v.port, attacker = f.port, x = v.x, y = sea });
            }
        }

        // Where along the floor the tentacle that's out lies (0..1 along its length): the outer two fifths, or the middle.
        public double SlapX(double u, double x1, double x2)
        {
            double w = x2 - x1;
            return slapSide < 0 ? x1 + w * 0.42 * u : slapSide > 0 ? x2 - w * 0.42 * u : x1 + w * (0.3 + 0.4 * u);
        }

        int slapGroup;
        void Slap(Fighter f, KrakenSpec k, double x1, double x2, double y, int step)
        {
            if (step == 0) slapGroup = nextUid++;
            const int n = 5;
            for (int i = 0; i < n; i++)
            {
                Projectiles.SpawnAt(this, f.port, f.charId, k.slap, SlapX((i + 0.5) / n, x1, x2), y, slapSide != 0 ? -slapSide : i < n / 2 ? -1 : 1);
                var p = projectiles[projectiles.Count - 1];
                p.group = slapGroup;
                foreach (var q in projectiles) // (whoever it caught on its way down it has already hit)
                    if (q != p && q.group == slapGroup) foreach (int port in q.hitPorts) if (!p.hitPorts.Contains(port)) p.hitPorts.Add(port);
            }
        }

        // Someone in the water, in place of the rest of their tick.
        void SeaTick(Fighter v)
        {
            var k = Kraken;
            if (k == null || v.state != FState.BURIED) { v.seaHold = 0; if (v.state == FState.BURIED) SeaFree(v, 1.6); return; } // (it's over, or a tentacle knocked them out of it)
            v.seaHold++;
            v.seaHurt += k.dps / 60;
            if (v.seaHurt >= 1)
            {
                v.seaHurt -= 1;
                SceneHit(fighters[krakenBy], v, 1);
            }
            bool under = v.percent >= k.escape;
            if (under) v.y -= 0.75;
            else
            {
                double to = SeaY() - GameData.Character(v.charId).height * 0.55;
                v.y += (to - v.y) * 0.12;
                bool press = Array.IndexOf(v.buf, 0) >= 0 || v.smashXAge == 0 || v.smashYAge == 0;
                if (press) { v.seaMash++; events.Add(new SimEvent { type = "seaStruggle", port = v.port, x = v.x, y = SeaY() }); }
                if (v.seaMash >= k.mash + v.percent * k.mashPerPercent) { v.seaHold = 0; SeaFree(v, 3.6); return; }
            }
            v.vx = v.vy = 0;
        }

        void SeaFree(Fighter v, double up)
        {
            v.EnterState(FState.AIR);
            v.vy = up;
            v.grounded = false;
            v.groundId = -1;
            v.intangible = Math.Max(v.intangible, 30);
            v.RefreshAirResources();
            events.Add(new SimEvent { type = "seaFree", port = v.port, x = v.x, y = v.y });
        }

        void EndKraken(Fighter f, KrakenSpec k)
        {
            krakenBy = -1;
            krakenLeft = krakenAge = slapAge = 0;
            f.blackout = 0;
            foreach (var v in fighters) if (v.seaHold > 0) { v.seaHold = 0; if (v.IsActive && v.state == FState.BURIED) SeaFree(v, 3.6); }
            events.Add(new SimEvent { type = "krakenEnd", port = f.port, x = f.x, y = f.y });
            if (k != null && k.back != null) f.EnterStateDeferred(FState.SPECIAL, k.back, true);
        }
    }
}
