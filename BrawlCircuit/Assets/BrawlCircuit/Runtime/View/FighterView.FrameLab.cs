// =============================================================================
// FighterView.FrameLab.cs - the Frame Lab's motion tools (the motion plan's Phase 0.2), in training and dev mode only.
// Presentation only.
//   * Ghosts: the fighter's last 3 poses, one per sim frame, drawn as fading blue silhouettes behind the body (onion
//     skin). With the frame step (4 / 5 keys) each step leaves one more ghost, so a move's spacing reads frame by frame.
//   * Motion log: every clip change per fighter, newest first: the world frame, from > to, the fade, the biggest pose gap
//     it bridged, the motion it carried on and the velocity break (how much the new clip's motion differs from the
//     motion on screen as it took over: the biggest change of any bone's turning speed, degrees per frame). The break is
//     measured one frame after the change, from the new clip's own motion.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // --- Ghosts -----------------------------------------------------------------------------------------------------
        const int GhostSlots = 4; // (the newest is the pose on screen: the 3 before it are drawn)
        static Material[] ghostMats;
        SkinnedMeshRenderer[] ghostSmrs;
        Mesh[,] ghostMesh;
        Matrix4x4[,] ghostAt;
        int ghostHead, ghostCount, ghostFrame = -1;

        // Called after Update each render frame: a new sim frame bakes the pose; the earlier ones are drawn.
        public void UpdateGhosts(int worldFrame, bool on)
        {
            if (!on || !isModel || body == null || !body.activeInHierarchy) { ghostCount = 0; ghostFrame = -1; return; }
            if (ghostSmrs == null)
            {
                ghostSmrs = body.GetComponentsInChildren<SkinnedMeshRenderer>(false);
                ghostMesh = new Mesh[GhostSlots, ghostSmrs.Length];
                ghostAt = new Matrix4x4[GhostSlots, ghostSmrs.Length];
            }
            if (ghostMats == null)
            {
                ghostMats = new Material[3];
                var sh = Shader.Find("Sprites/Default");
                for (int k = 0; k < 3; k++)
                    ghostMats[k] = new Material(sh) { color = new Color(0.45f, 0.75f, 1f, 0.34f - 0.1f * k), renderQueue = 3100 };
            }
            if (worldFrame != ghostFrame)
            {
                ghostFrame = worldFrame;
                ghostHead = (ghostHead + 1) % GhostSlots;
                for (int i = 0; i < ghostSmrs.Length; i++)
                {
                    var smr = ghostSmrs[i];
                    if (smr == null || !smr.enabled || smr.sharedMesh == null) continue;
                    ghostMesh[ghostHead, i] ??= new Mesh();
                    smr.BakeMesh(ghostMesh[ghostHead, i], true);
                    ghostAt[ghostHead, i] = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                }
                ghostCount = Mathf.Min(GhostSlots, ghostCount + 1);
            }
            // a little behind the body, so where a ghost lies on it (a part that didn't move) the body hides it
            var cam = Camera.main;
            var back = cam != null ? cam.transform.forward * ((float)def.height * holder.lossyScale.y * 0.03f) : Vector3.zero;
            for (int k = 1; k < ghostCount; k++)
            {
                int slot = (ghostHead - k + GhostSlots) % GhostSlots;
                for (int i = 0; i < ghostSmrs.Length; i++)
                {
                    var m = ghostMesh[slot, i];
                    if (m == null || ghostSmrs[i] == null) continue;
                    var at = Matrix4x4.Translate(back) * ghostAt[slot, i];
                    for (int s = 0; s < m.subMeshCount; s++) Graphics.DrawMesh(m, at, ghostMats[k - 1], ghostSmrs[i].gameObject.layer, null, s);
                }
            }
        }

        void DestroyGhosts()
        {
            if (ghostMesh == null) return;
            foreach (var m in ghostMesh) if (m != null) Object.Destroy(m);
            ghostMesh = null;
            ghostSmrs = null;
        }

        // --- Motion log ---------------------------------------------------------------------------------------------------
        public static bool MotionLogOn;  // the Frame Lab's motion log (GameLoop: training / dev mode)
        public static int LogFrame;      // the world frame, for the log's lines (GameLoop sets it before the views update)
        const int HistoryLength = 10;
        public static readonly List<string>[] MotionHistory = NewHistory();
        static List<string>[] NewHistory()
        {
            var h = new List<string>[8];
            for (int i = 0; i < h.Length; i++) h[i] = new List<string>();
            return h;
        }

        readonly Dictionary<Transform, Vector3> boneVelRaw = new Dictionary<Transform, Vector3>(); // (unclamped, rad / frame)
        readonly Dictionary<Transform, Vector3> breakOld = new Dictionary<Transform, Vector3>();
        readonly Dictionary<Transform, (Vector3 p, Quaternion r, Vector3 s)> breakPose = new Dictionary<Transform, (Vector3, Quaternion, Vector3)>();
        bool breakPending;
        GlbClip breakClip;
        float breakT0;
        string breakEntry;

        // a clip change just logged (LogBlend): into the history, its velocity break to be measured next frame
        void HistoryAdd(string line)
        {
            if (!MotionLogOn) { breakPending = false; return; }
            var h = MotionHistory[port % MotionHistory.Length];
            breakEntry = $"f{LogFrame,6}  {line}  break ?";
            h.Insert(0, breakEntry);
            if (h.Count > HistoryLength) h.RemoveAt(h.Count - 1);
            breakOld.Clear();
            foreach (var kv in boneVelRaw) breakOld[kv.Key] = kv.Value;
            breakClip = curClip;
            breakT0 = curTime;
            breakPending = true;
        }

        // After the clip is posed: one frame on from a change, the new clip's own motion against what was on screen.
        void MeasureBreak(float dtFrames)
        {
            if (!breakPending) return;
            var h = MotionHistory[port % MotionHistory.Length];
            int at = h.IndexOf(breakEntry);
            if (curClip != breakClip || at < 0) { breakPending = false; if (at >= 0) h[at] = breakEntry.Replace("break ?", "break -"); return; }
            if (dtFrames < 0.01f || Mathf.Abs(curTime - breakT0) < 1e-5f) return;
            breakPending = false;
            breakPose.Clear();
            foreach (var b in bones.Values) if (b != null) breakPose[b] = (b.localPosition, b.localRotation, b.localScale);
            breakClip.Apply(bones, breakT0);
            float worst = 0;
            string worstBone = "";
            foreach (var kv in breakPose)
            {
                var t = kv.Key;
                var dq = kv.Value.r * Quaternion.Inverse(t.localRotation);
                if (dq.w < 0) dq = new Quaternion(-dq.x, -dq.y, -dq.z, -dq.w);
                dq.ToAngleAxis(out float deg, out var axis);
                if (float.IsNaN(axis.x) || deg < 1e-4f) axis = Vector3.zero;
                var vNew = axis * (deg * Mathf.Deg2Rad / dtFrames);
                breakOld.TryGetValue(t, out var vOld);
                float d = (vNew - vOld).magnitude * Mathf.Rad2Deg;
                if (d > worst) { worst = d; worstBone = t.name; }
            }
            foreach (var kv in breakPose) { kv.Key.localPosition = kv.Value.p; kv.Key.localRotation = kv.Value.r; kv.Key.localScale = kv.Value.s; }
            h[at] = breakEntry.Replace("break ?", $"break {worst:0}°/f ({worstBone})");
        }

        // (TrackBoneVelocity: the turning speed as it is, for the break)
        void TrackRawVelocity(Transform t, Quaternion was, Quaternion now, float dtFrames)
        {
            if (!MotionLogOn) return;
            var dq = now * Quaternion.Inverse(was);
            if (dq.w < 0) dq = new Quaternion(-dq.x, -dq.y, -dq.z, -dq.w);
            dq.ToAngleAxis(out float deg, out var axis);
            if (float.IsNaN(axis.x) || deg < 1e-4f) axis = Vector3.zero;
            boneVelRaw[t] = axis * (deg * Mathf.Deg2Rad / dtFrames);
        }
    }
}
