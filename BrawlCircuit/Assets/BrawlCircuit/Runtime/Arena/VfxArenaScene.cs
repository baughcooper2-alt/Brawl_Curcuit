// =============================================================================
// VfxArenaScene.cs - the Combat VFX Test Arena's scene marker. It sits on the
// one object in Assets/BrawlCircuit/Scenes/CombatVFX_TestArena.unity: with that
// scene open, pressing Play starts the game straight in the arena (GameLoop:
// VfxArena) instead of the title menu. Any other scene runs the game as usual.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit.Arena
{
    public class VfxArenaScene : MonoBehaviour
    {
        public static VfxArenaScene Current { get; private set; }

        [Tooltip("The fighter you play the first time the arena opens (after that, the last one picked there).")]
        public string fighter = "darwin";
        [Tooltip("The training dummy the first time the arena opens (after that, the last one picked there).")]
        public string dummy = "duddud";

        // (before GameLoop boots: it boots after the scene has loaded)
        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
