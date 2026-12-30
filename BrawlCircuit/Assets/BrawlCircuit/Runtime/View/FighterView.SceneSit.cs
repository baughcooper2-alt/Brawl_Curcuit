// =============================================================================
// FighterView.SceneSit.cs - a cutscene's puppet put in a chair, and shocked in it (whoever Darwin's ultimate has caught). Laid over
// whatever clip they're in, aimed limb by limb along the bones every fighter has, so any body sits. Path keys (VictorySequence.cs):
//   sit   0..1  sat down: their hips come down to where they stand (path y is the seat), arms along the rests
//   zap   0..1  the current through them: limbs thrown out stiff, shaking, head back
// =============================================================================
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        public float sit, zap;

        // (put back by WardRestore, newest first)
        void UpdateSceneSit(float time)
        {
            if (sit <= 0) return;
            Vector3 F = root.transform.right, U = root.transform.up, S = root.transform.forward;
            var hips = Bone("hips");
            if (hips == null) return;
            float beat = Mathf.Floor(time * 34);
            float N(float seed) => (Mathf.Repeat(Mathf.Sin((beat + seed) * 12.9898f) * 43758.5453f, 1) * 2 - 1) * zap;
            void Aim(string bone, string to, Vector3 dir)
            {
                Transform b = Bone(bone), c = Bone(to);
                if (b == null || c == null) return;
                wardWas.Insert(0, (b, b.localRotation));
                b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(c.position - b.position, dir), sit) * b.rotation;
            }
            Aim(Bone("spine") != null ? "spine" : "hips", "head", U - F * (0.10f + 0.16f * zap) + S * N(1) * 0.07f);
            int k = 2;
            foreach (var side in new[] { ".l", ".r" })
            {
                var leg = Bone("upperleg" + side);
                float o = leg != null ? Mathf.Sign(Vector3.Dot(leg.position - hips.position, S)) : 1;
                Aim("upperleg" + side, "lowerleg" + side, F + S * o * 0.26f + U * (-0.06f + N(k++) * 0.10f));
                Aim("lowerleg" + side, "foot" + side, Vector3.Lerp(F * 0.10f - U, F * 0.95f - U * 0.35f, zap * 0.8f) + S * N(k++) * 0.16f);
                Aim("upperarm" + side, "lowerarm" + side, F * 0.30f - U * (0.80f - 0.15f * zap) + S * o * (0.42f + 0.12f * zap) + F * N(k++) * 0.10f);
                Aim("lowerarm" + side, "hand" + side, F - U * 0.10f + S * o * 0.05f + U * N(k++) * 0.08f);
            }
            var head = Bone("head");
            if (head != null && zap > 0)
            {
                wardWas.Insert(0, (head, head.localRotation));
                head.rotation = Quaternion.AngleAxis(16 * zap + N(21) * 9, S) * Quaternion.AngleAxis(N(22) * 13, U) * head.rotation;
            }
        }
    }
}
