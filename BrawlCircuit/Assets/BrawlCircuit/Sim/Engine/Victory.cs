// =============================================================================
// Victory.cs - who the results screen shows celebrating, and which version of their victory the match calls for
// (the victory sequences themselves are the view's: Runtime/View/VictorySequence.cs, data/victories.json).
//
// Read-only on the finished match: nothing here changes the world.
//   Celebrants: the winner (in a team battle the whole winning team, the winner first). An M&M's partner celebrates only if
//               she is still standing at the end: one KO'd and waiting for the other (duoOut) stays down, and if the leader
//               (Red) is the one down, Yellow celebrates alone.
//   Variant:    Iron Man by what's left of his armour (CharacterDef.endo with pieces): "full", "partial_<the next part to come
//               off>", or "none" once it's all gone. The M&M's by who's standing: "both", "red" or "yellow". Anyone else: null
//               (their one victory). The sequence keeps the armour as it ended: it never puts a piece back on.
// =============================================================================
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public static class Victory
    {
        // On their feet when the match ended (not KO'd, not out, not an M&M waiting down for the other).
        public static bool Standing(Fighter f) => f.IsActive && !f.duoOut;

        public static List<int> Celebrants(SimWorld w)
        {
            var ports = new List<int>();
            if (w.winner < 0 || w.winner >= w.fighters.Count) return ports;
            void Add(Fighter f)
            {
                if (f == null || ports.Contains(f.port)) return;
                var mate = f.duoMate >= 0 && f.duoMate < w.fighters.Count ? w.fighters[f.duoMate] : null;
                if (mate == null) { ports.Add(f.port); return; }
                // a duo: whichever of the two is standing (both, or the one left), the leader first; if somehow neither is,
                // the leader alone
                var lead = f.duoSecond ? mate : f;
                var second = f.duoSecond ? f : mate;
                bool a = Standing(lead), b = Standing(second);
                if (a || !b) ports.Add(lead.port);
                if (b) ports.Add(second.port);
            }
            Add(w.fighters[w.winner]);
            if (w.winnerTeam >= 0)
                foreach (var f in w.fighters)
                    if (f.team == w.winnerTeam && !f.duoSecond) Add(f);
            return ports;
        }

        public static string Variant(SimWorld w, Fighter f)
        {
            var def = GameData.Character(f.baseChar ?? f.charId);
            if (def == null) return null;
            var mate = f.duoMate >= 0 && f.duoMate < w.fighters.Count ? w.fighters[f.duoMate] : null;
            if (def.duo != null && mate != null)
            {
                var lead = f.duoSecond ? mate : f;
                var second = f.duoSecond ? f : mate;
                bool a = Standing(lead), b = Standing(second);
                return a && b ? "both" : b ? "yellow" : "red";
            }
            var en = def.endo;
            if (en != null && en.pieces.Count > 0 && en.parts.Count > 0)
            {
                int stage = System.Math.Max(0, f.endoStage);
                if (stage == 0) return "full";
                if (stage >= en.parts.Count) return "none";
                return "partial_" + en.parts[stage];
            }
            return null;
        }
    }
}
