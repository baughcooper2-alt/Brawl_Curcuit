// =============================================================================
// FighterView.Tails.cs - Kurenai's tails as the measure of her sword (Fighter.moon): they catch fire one at a time as it fills, the low ones
// first, and with all of it in there two spirit tails rise between them, making nine. As the ghost uses the power up they go out again.
// One extra skinned mesh, cut from her own body's tails (FoxTail.shader), on only while there's something to show. Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // in the order they light
        public static readonly string[] ChargeTails = { "cloth_tail_low_l", "cloth_tail_low_r", "cloth_tail_mid_l", "cloth_tail_mid_r", "cloth_tail_up_l", "cloth_tail_up_r", "tail" };
        const int ChargeBones = 6;
        // the two spirits: whose shape and sway each has, where it stands (degrees back from straight up, and out to the side), and how much bigger it is
        static readonly (string of, float back, float aside, float big)[] SpiritTails = { ("cloth_tail_up_l", 33, -8, 1.62f), ("cloth_tail_up_r", 6, 8, 1.42f) };
        static readonly int LitId = Shader.PropertyToID("_Lit"), BeatId = Shader.PropertyToID("_Beat");
        static Material tailMat;
        SkinnedMeshRenderer tailFire;
        bool tailTried;
        MaterialPropertyBlock tailBlock;
        readonly Vector3[] spiritWay = new Vector3[2]; // the way the tail each is copied from points, evened out: the rest is its sway
        readonly float[] tailLit = new float[9];
        readonly List<(Transform from, Transform to, int spirit, bool root)> spiritBones = new List<(Transform, Transform, int, bool)>();

        void MakeTails()
        {
            tailTried = true;
            var sh = Resources.Load<Shader>("BrawlCircuit/FoxTail");
            if (sh == null) return;
            if (tailMat == null) tailMat = new Material(sh);
            foxSmrs ??= body.GetComponentsInChildren<SkinnedMeshRenderer>(false); // (before there's one more)
            foreach (var smr in foxSmrs)
            {
                var m = smr.sharedMesh;
                var at = new Dictionary<int, (int tail, int bone)>();
                for (int b = 0; b < smr.bones.Length; b++)
                    for (int t = 0; t < ChargeTails.Length; t++)
                        if (smr.bones[b] != null && smr.bones[b].name.StartsWith(ChargeTails[t] + ".") && int.TryParse(smr.bones[b].name.Substring(ChargeTails[t].Length + 1), out int n)) at[b] = (t, n);
                var ws = m != null ? m.boneWeights : null;
                if (at.Count < ChargeTails.Length * ChargeBones || ws == null || ws.Length == 0) continue;
                // whose each corner is, and how far along
                var whose = new int[ws.Length];
                var along = new float[ws.Length];
                for (int i = 0; i < ws.Length; i++)
                {
                    float sum = 0, far = 0, best = 0;
                    whose[i] = -1;
                    void Take(int b, float w)
                    {
                        if (w <= 0 || !at.TryGetValue(b, out var a)) return;
                        sum += w; far += w * a.bone / (ChargeBones - 1f);
                        if (w > best) { best = w; whose[i] = a.tail; }
                    }
                    var q = ws[i];
                    Take(q.boneIndex0, q.weight0); Take(q.boneIndex1, q.weight1); Take(q.boneIndex2, q.weight2); Take(q.boneIndex3, q.weight3);
                    if (sum < 0.5f) whose[i] = -1; else along[i] = far / sum;
                }
                var bones = new List<Transform>(smr.bones);
                var binds = new List<Matrix4x4>(m.bindposes);
                // the spirits' bones: the same chain again
                var twin = new Dictionary<int, int>[SpiritTails.Length];
                for (int s = 0; s < SpiritTails.Length; s++)
                {
                    twin[s] = new Dictionary<int, int>();
                    int t = System.Array.IndexOf(ChargeTails, SpiritTails[s].of);
                    Transform last = null;
                    for (int n = 0; n < ChargeBones; n++)
                    {
                        int src = -1;
                        foreach (var kv in at) if (kv.Value == (t, n)) src = kv.Key;
                        if (src < 0) return;
                        var g = new GameObject("spirit_" + s + "_" + n).transform;
                        g.SetParent(n == 0 ? smr.bones[src].parent : last, false);
                        spiritBones.Add((smr.bones[src], g, s, n == 0));
                        twin[s][src] = bones.Count;
                        bones.Add(g);
                        binds.Add(binds[src]);
                        last = g;
                    }
                }
                var v = m.vertices; var no = m.normals; var uv = m.uv; var tri = m.triangles;
                var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nt = new List<Vector3>(); var nw = new List<BoneWeight>(); var ni = new List<int>();
                void Cut(int tail, int as_, Dictionary<int, int> to)
                {
                    var map = new Dictionary<int, int>();
                    for (int k = 0; k < tri.Length; k += 3)
                    {
                        if (whose[tri[k]] != tail || whose[tri[k + 1]] != tail || whose[tri[k + 2]] != tail) continue;
                        for (int c = 0; c < 3; c++)
                        {
                            int i = tri[k + c];
                            if (!map.TryGetValue(i, out int j))
                            {
                                map[i] = j = nv.Count;
                                nv.Add(v[i]); nn.Add(no[i]); nu.Add(uv.Length > i ? uv[i] : Vector2.zero); nt.Add(new Vector3(as_, along[i], to != null ? 1 : 0));
                                var w = ws[i];
                                if (to != null)
                                {
                                    if (to.TryGetValue(w.boneIndex0, out int a)) w.boneIndex0 = a;
                                    if (to.TryGetValue(w.boneIndex1, out a)) w.boneIndex1 = a;
                                    if (to.TryGetValue(w.boneIndex2, out a)) w.boneIndex2 = a;
                                    if (to.TryGetValue(w.boneIndex3, out a)) w.boneIndex3 = a;
                                }
                                nw.Add(w);
                            }
                            ni.Add(j);
                        }
                    }
                }
                for (int t = 0; t < ChargeTails.Length; t++) Cut(t, t, null);
                for (int s = 0; s < SpiritTails.Length; s++) Cut(System.Array.IndexOf(ChargeTails, SpiritTails[s].of), ChargeTails.Length + s, twin[s]);
                var made = new Mesh { name = "kurenai tails" };
                if (nv.Count > 65000) made.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                made.SetVertices(nv); made.SetNormals(nn); made.SetUVs(0, nu); made.SetUVs(1, nt);
                made.SetTriangles(ni, 0);
                made.boneWeights = nw.ToArray();
                made.bindposes = binds.ToArray();
                made.RecalculateBounds();
                var go = new GameObject("tail fire");
                go.layer = smr.gameObject.layer;
                go.transform.SetParent(smr.transform.parent, false);
                go.transform.localPosition = smr.transform.localPosition; go.transform.localRotation = smr.transform.localRotation; go.transform.localScale = smr.transform.localScale;
                tailFire = go.AddComponent<SkinnedMeshRenderer>();
                tailFire.sharedMesh = made;
                tailFire.bones = bones.ToArray();
                tailFire.rootBone = smr.rootBone;
                tailFire.sharedMaterial = tailMat;
                tailFire.updateWhenOffscreen = true;
                tailFire.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tailFire.receiveShadows = false;
                tailFire.enabled = false;
                return;
            }
        }

        // After the pose (and after her ghost has borrowed her bones and given them back).
        void TailFire(Fighter f, float dtFrames)
        {
            float k = f.IsActive && f.state != FState.RESPAWN ? Mathf.Clamp01(f.moon / (float)def.kurenai.moon.full) : 0;
            if (tailFire == null && (k <= 0 || tailTried)) return;
            if (tailFire == null) { MakeTails(); if (tailFire == null) return; }
            float most = 0;
            for (int i = 0; i < 9; i++)
            {
                float to = i < 7 ? Mathf.Clamp01(k * 7 - i) : k >= 1 ? 1 : 0;
                tailLit[i] = Mathf.MoveTowards(tailLit[i], to, dtFrames / (i < 7 ? 5f : 16f));
                most = Mathf.Max(most, tailLit[i]);
            }
            bool see = most > 0.004f && foxSmrs.Length > 0 && foxSmrs[0] != null && foxSmrs[0].enabled && foxSmrs[0].gameObject.activeInHierarchy;
            if (tailFire.enabled != see) tailFire.enabled = see;
            if (!see) return;
            var ahead = root.transform.forward;
            var side = root.transform.right;
            foreach (var (from, to, s, first) in spiritBones)
            {
                to.localPosition = from.localPosition;
                to.localRotation = from.localRotation;
                to.localScale = from.localScale;
                if (!first) continue;
                float up = Mathf.SmoothStep(0, 1, tailLit[7 + s]);
                var sp = SpiritTails[s];
                // (in her own space, so that turning round doesn't count as swaying)
                var tip = from;
                while (tip.childCount > 0 && tip.name[tip.name.Length - 1] < '0' + ChargeBones - 1) tip = tip.GetChild(0);
                var way = Quaternion.Inverse(root.transform.rotation) * (tip.position - from.position).normalized;
                spiritWay[s] = tailLit[7 + s] < 0.1f || spiritWay[s] == Vector3.zero ? way : Vector3.Slerp(spiritWay[s], way, 1 - Mathf.Pow(0.94f, dtFrames));
                float b = sp.back * Mathf.Deg2Rad;
                var stand = root.transform.up * Mathf.Cos(b) - ahead * Mathf.Sin(b) + side * Mathf.Sin(sp.aside * Mathf.Deg2Rad);
                to.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(root.transform.rotation * spiritWay[s], stand), up) * from.rotation;
                to.localScale = from.localScale * Mathf.Lerp(0.6f, sp.big, up);
            }
            tailBlock ??= new MaterialPropertyBlock();
            tailBlock.SetFloatArray(LitId, tailLit);
            tailBlock.SetFloat(BeatId, k >= 1 ? 0.5f + 0.5f * Mathf.Sin(Time.time * 6) : 0);
            tailFire.SetPropertyBlock(tailBlock);
        }

        void DestroyTails()
        {
            if (tailFire != null) { if (tailFire.sharedMesh != null) Object.Destroy(tailFire.sharedMesh); Object.Destroy(tailFire.gameObject); }
            foreach (var (_, to, _, first) in spiritBones) if (first && to != null) Object.Destroy(to.gameObject);
            spiritBones.Clear();
            tailFire = null;
        }
    }
}
