// TEAM ULTIMATE: in a team match, a teammate whose meter is full too can answer an ultimate with their own (TeamWindow ticks to do
// it). Both then hit harder for a while (Fighter.teamBoost), and the call-out names the two of them (GameUI.Breaker.cs).
//   "teamCall"   port: a teammate who could answer      "teamSuper"  port: who answered, attacker: whose ultimate it answers
namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        public const int TeamWindow = 100, TeamTicks = 60 * 4;
        public const double TeamPower = 1.35;
        public int breakerMate = -1;          // the call-out on now is a TEAM ULTIMATE with this one (port)

        // Whose ultimate f could answer now (null: nobody's).
        public Fighter TeamOpen(Fighter f)
        {
            if (!teams || !SurgeReady(f)) return null;
            foreach (var q in fighters)
                if (q.team == f.team && q.player != f.player && q.ultAge > 0 && q.ultAge <= TeamWindow && q.teamBoost <= 0 && q.IsActive && q.state != FState.KO) return q;
            return null;
        }

        // f's ultimate has just begun, answering `with` (or nobody's: then whoever could answer it is told).
        void TeamUltimate(Fighter f, Fighter with)
        {
            f.ultAge = 1;
            breakerMate = with?.port ?? -1;
            if (with != null)
            {
                f.teamBoost = with.teamBoost = TeamTicks;
                events.Add(new SimEvent { type = "teamSuper", port = f.port, attacker = with.port, x = f.x, y = f.y + GameData.Character(f).height * 0.5 });
                return;
            }
            foreach (var q in fighters)
                if (q != f && TeamOpen(q) == f && !q.duoSecond) events.Add(new SimEvent { type = "teamCall", port = q.port, attacker = f.port, x = q.x, y = q.y + GameData.Character(q).height });
        }

        void TickTeam()
        {
            foreach (var f in fighters)
            {
                if (f.teamBoost > 0) f.teamBoost--;
                if (f.ultAge > 0 && ++f.ultAge > TeamWindow) f.ultAge = 0;
            }
        }
    }
}
