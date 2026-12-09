// =============================================================================
// CombatAudioSettings.cs - an asset holding the combat sound tuning for every
// fighter (AudioTuning: volumes, tiers, variation, voices, the mix limiter,
// per-category volume / pitch). The game loads Resources/BrawlCircuit/
// CombatAudioSettings; the sounds themselves are StreamingAssets/sounds/combat
// and the characters' / attacks' own choices StreamingAssets/data/hitfx.json.
// Create another with Assets > Create > Brawl Circuit > Combat Audio Settings.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit.Feel
{
    [CreateAssetMenu(menuName = "Brawl Circuit/Combat Audio Settings", fileName = "CombatAudioSettings")]
    public class CombatAudioSettings : ScriptableObject
    {
        public AudioTuning tuning = new AudioTuning();
    }
}
