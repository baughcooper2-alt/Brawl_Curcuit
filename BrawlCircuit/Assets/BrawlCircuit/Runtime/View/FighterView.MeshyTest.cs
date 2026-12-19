// =============================================================================
// FighterView.MeshyTest.cs - TEMPORARY: the Meshy motion test (GameLoop.MeshyTest.cs). A clip forced onto this view in
// place of what the sim state would pick (the clip viewer), looping at previewTime seconds. Remove this file with the test.
// =============================================================================
namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // Darwin's moves rebuilt from the Meshy batch (docs/darwin-moveset.md): the old psychic effects (palm orb, barrier
        // dome, charge sphere and brain glow) are left off them.
        public static bool DarwinNewMove(string move) =>
            move == "fsmash" || move == "usmash" || move == "nspecial" || move == "sspecial" || move == "dspecial";

        public string previewClip; // a clip ref shown in place of the state's pick (null: none)
        public float previewTime;  // seconds into it (looped)

        Sel? PreviewSel()
        {
            if (previewClip == null) return null;
            return new Sel { key = "preview:" + previewClip, clip = previewClip, loop = true, value = previewTime };
        }
    }
}
