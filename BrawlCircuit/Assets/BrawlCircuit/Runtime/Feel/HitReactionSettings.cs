// =============================================================================
// HitReactionSettings.cs - an asset holding the hit reaction tuning for every
// fighter (ReactionTuning). The game loads Resources/BrawlCircuit/
// HitReactionSettings; select it in the Project window to change the values
// (or select "Brawl Circuit" > CombatFeel while playing to tune them live).
// Create another with Assets > Create > Brawl Circuit > Hit Reaction Settings.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit.Feel
{
    [CreateAssetMenu(menuName = "Brawl Circuit/Hit Reaction Settings", fileName = "HitReactionSettings")]
    public class HitReactionSettings : ScriptableObject
    {
        public ReactionTuning tuning = new ReactionTuning();
    }
}
