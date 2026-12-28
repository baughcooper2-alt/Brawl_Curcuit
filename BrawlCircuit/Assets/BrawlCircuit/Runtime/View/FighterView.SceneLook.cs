// =============================================================================
// FighterView.SceneLook.cs - a cutscene's puppet looking about and taking fright (whoever is under Maverick's warhead). Laid over
// whatever clip they're in, straight onto the bones every fighter has, so anyone can be caught by it. Path keys (VictorySequence.cs):
//   lookYaw    degrees their head is turned to one side (+) or the other
//   lookPitch  degrees it is tipped back
//   shock      0..1, how much what they see frightens them
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        public float lookYaw, lookPitch, shock;
        bool LookingAbout => lookYaw != 0 || lookPitch != 0 || shock > 0;

        // (put back by WardRestore, newest first)
        void UpdateSceneLook()
        {
            if (lookYaw == 0 && lookPitch == 0) return;
            var up = root.transform.up;
            foreach (var (name, share) in new[] { ("chest", 0.25f), ("neck", 0.25f), ("head", 0.75f) })
            {
                var b = Bone(name);
                if (b == null) continue;
                wardWas.Insert(0, (b, b.localRotation));
                b.rotation = Quaternion.AngleAxis(lookYaw * share, up) * Quaternion.AngleAxis(lookPitch * share, root.transform.forward) * b.rotation; // (they face their root's +X)
            }
        }

        // Instead of what their face would show; returned: how fast it gets there.
        float SceneFace()
        {
            System.Array.Clear(faceTo, 0, FaceParts);
            F(BrowUp, 0.35f); F(BrowSad, 0.3f);
            if (shock > 0) Shock(1.4f * shock);
            return 0.5f;
        }

        Vector2 SceneGaze() => new Vector2(lookYaw * 0.25f, lookPitch * 0.22f);
    }
}
