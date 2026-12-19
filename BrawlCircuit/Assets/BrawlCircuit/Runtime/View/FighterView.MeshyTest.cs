// =============================================================================
// FighterView.MeshyTest.cs - TEMPORARY: the Meshy motion test (GameLoop.MeshyTest.cs). A clip forced onto this view in
// place of what the sim state would pick (the clip viewer), looping at previewTime seconds. The Meshy test clips live in
// assets/models/meshytest_anims.glb (tools/rigfix/meshy_retarget.py: Darwin's own skeleton), played as
// "lib:meshytest::<clip>". Remove this file with the test.
// =============================================================================
namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        public const string MeshyLib = "lib:meshytest::";
        public string previewClip; // a clip ref shown in place of the state's pick (null: none)
        public float previewTime;  // seconds into it (looped)

        Sel? PreviewSel()
        {
            if (previewClip == null) return null;
            return new Sel { key = "preview:" + previewClip, clip = previewClip, loop = true, value = previewTime };
        }
    }
}
