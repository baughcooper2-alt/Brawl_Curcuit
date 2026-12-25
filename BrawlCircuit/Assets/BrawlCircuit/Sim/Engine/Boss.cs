// =============================================================================
// Boss.cs - a fighter with health instead of a percent (PlayerConfig.hp: Arcade's champion, Story's). What hurts them comes off
// it, and they're always knocked back as if at BossPercent: a hit under their poise doesn't flinch them, nobody can grab them,
// a fall costs them a fifth, and the blow that empties it sends them out of the arena.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        public const double BossPercent = 40, BossFall = 0.2;

        // End of a tick: what the hits just did to every boss.
        void TickBosses()
        {
            foreach (var f in fighters)
            {
                if (f.hpMax <= 0 || f.stocks <= 0) continue;
                double hurt = f.percent - BossPercent;
                f.percent = f.statPercent = BossPercent;
                if (hurt <= 0 || f.hp <= 0) continue;
                f.hp = Math.Max(0, f.hp - hurt);
                if (f.hp > 0) continue;
                double away = f.lastHitBy >= 0 && fighters[f.lastHitBy].x > f.x ? 180 - 48 : 48;
                Combat.StartLaunch(this, f, f.lastHitBy, new PendingLaunch { kb = 420, angle = away, sdi = 0 }, 40);
                events.Add(new SimEvent { type = "bossDown", port = f.port, attacker = f.lastHitBy, x = f.x, y = f.y + GameData.Character(f).height * 0.5 });
            }
        }

        // A boss out of the arena with health left: it costs them some, not their stock.
        bool BossFell(Fighter f)
        {
            if (f.hpMax <= 0 || f.hp <= 0) return false;
            f.hp = Math.Max(0, f.hp - f.hpMax * BossFall);
            return f.hp > 0;
        }
    }

    public static partial class Combat
    {
        static bool Shrugs(Fighter v, double kb) => v.hpMax > 0 && v.hp > 0 && kb < v.poise;
    }
}
