// =============================================================================
// FighterView.Ward.cs - a cutscene's puppet holding both hands out in front of them, palms out, to keep somebody off
// (the one in the hallway in Kaiser's Breach and Clear). It is laid over whatever clip they're in, straight onto the arm bones
// every fighter has, so anyone can be caught by it. 0: not at all, 1: arms right up (a path key "ward": VictorySequence.cs).
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        public float ward;
        readonly List<(Transform t, Quaternion r)> wardWas = new List<(Transform, Quaternion)>();

        void WardRestore()
        {
            foreach (var (t, r) in wardWas) if (t != null) t.localRotation = r;
            wardWas.Clear();
        }

        void UpdateWard(float time)
        {
            if (ward <= 0) return;
            Transform ul = Bone("upperarm.l"), ur = Bone("upperarm.r");
            if (ul == null || ur == null) return;
            Vector3 fwd = root.transform.right, up = root.transform.up; // (a fighter faces their root's +X)
            var across = Vector3.ProjectOnPlane(ul.position - ur.position, up);
            across = Vector3.ProjectOnPlane(across, fwd).normalized;
            float shiver = Mathf.Sin(time * 31) * 0.025f;
            foreach (var s in new[] { ".l", ".r" })
            {
                Transform upper = Bone("upperarm" + s), lower = Bone("lowerarm" + s), hand = Bone("hand" + s);
                if (lower == null || hand == null) continue;
                var outw = s == ".l" ? across : -across;
                float high = s == ".l" ? 0.10f : 0f; // (not a mirror image: one hand a little higher)
                Aim(upper, lower.position - upper.position, fwd * 0.90f + outw * 0.34f - up * (0.34f - high));
                Aim(lower, hand.position - lower.position, fwd * 0.95f - outw * 0.12f + up * (0.20f + high + shiver));
                // the hand bent back, fingers up; then turned about them until the thumb is on the inside, so the palm faces out
                Transform thumb = null;
                var tips = Vector3.zero;
                foreach (Transform c in hand)
                {
                    string n = c.name.ToLowerInvariant();
                    if (n.Contains("slot") || n.Contains("socket")) continue;
                    if (n.Contains("thumb")) thumb = c;
                    else tips += c.position - hand.position;
                }
                if (tips.sqrMagnitude < 1e-8f) tips = hand.position - lower.position; // (no fingers of its own: it runs on from the forearm)
                var fingers = up * 0.92f + fwd * 0.30f + outw * 0.12f;
                Aim(hand, tips, fingers);
                if (thumb == null) continue;
                fingers.Normalize();
                Vector3 is_ = Vector3.ProjectOnPlane(thumb.position - hand.position, fingers), want = Vector3.ProjectOnPlane(-outw, fingers);
                if (is_.sqrMagnitude > 1e-8f) Turn(hand, Quaternion.AngleAxis(Vector3.SignedAngle(is_, want, fingers) * ward, fingers));
            }
        }

        void Aim(Transform bone, Vector3 from, Vector3 to) => Turn(bone, Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), ward));

        void Turn(Transform bone, Quaternion by)
        {
            wardWas.Insert(0, (bone, bone.localRotation)); // (put back newest first)
            bone.rotation = by * bone.rotation;
        }
    }
}
