// =============================================================================
// Players.cs - who counts as a player in the match (1-on-1 rules, results) and which fighter a player's input drives.
// Every fighter is one player's own; kept as hooks in case a future character is played as more than one body.
// =============================================================================
namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        // Players in the match: 1-on-1 rules, the results.
        public int PlayerCount => fighters.Count;

        // The fighter a player's input drives.
        public Fighter Controlled(int player)
        {
            if (player < 0 || player >= fighters.Count) return null;
            return fighters[player];
        }
    }
}
