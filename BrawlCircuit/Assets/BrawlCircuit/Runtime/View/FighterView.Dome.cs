// =============================================================================
// FighterView.Dome.cs - a glass dome over part of the body (Darwin's brain: models.json "dome").
// The model itself has no glass: its brain sits bare in a metal band. The dome is built once when the model loads, as a
// mesh of its own on that one bone (brain_dome), so whatever the clip does it stays exactly on the brain: it can't slide
// off or tear the way glass skinned into the body did in the vendor's rig repairs.
// Sized from the bind pose: the vertices whose strongest weight is on the bone (the brain and its band), their middle 94%
// on each axis (a strap or stray piece doesn't stretch it), padded by `pad`. Its rim sits `seat` of their height up from
// their bottom, inside the band. Drawn see-through with a bright edge (the shield's Bubble shader). Presentation only.
// =============================================================================
using BrawlCircuit.Sim;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        Material domeMat;
        Mesh domeMesh;
        Transform domeLid;       // the glass, which swings back on its hinge behind his head when something has to come out of it
        Vector3 domeHinge, domeAxis;

        // Open for his tesla coil and his Brain Geyser: thrown back, held, dropped shut again with a bounce.
        void SwingDome(Fighter f, bool inMove)
        {
            if (domeLid == null) return;
            float n = f.stateFrame + subFrame, open = 0;
            if (inMove && (f.move == "utilt" || f.move == "usmash"))
            {
                float from = f.move == "utilt" ? 3 : 13, shut = f.move == "utilt" ? 27 : 32;
                if (n < shut) open = Mathf.Clamp01((n - from) / 3) * (1 + 0.12f * Mathf.Sin(Mathf.Clamp01((n - from - 3) / 6) * Mathf.PI));
                else { float t = Mathf.Clamp01((n - shut) / 9); open = 1 - t * t + 0.10f * Mathf.Sin(Mathf.Clamp01((n - shut - 9) / 6) * Mathf.PI); }
            }
            var q = Quaternion.AngleAxis(-108 * open, domeAxis);
            domeLid.localRotation = q;
            domeLid.localPosition = domeHinge - q * domeHinge;
        }

        void BuildDome(GameObject model, DomeSpec spec)
        {
            if (string.IsNullOrEmpty(spec.bone)) return;
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                int bi = System.Array.FindIndex(smr.bones, b => b != null && (b.name == spec.bone || Clean(b.name) == Clean(spec.bone)));
                if (bi < 0 || bi >= mesh.bindposes.Length) continue;
                var weights = mesh.boneWeights;
                var verts = mesh.vertices;
                if (weights.Length != verts.Length) continue;
                var xs = new List<float>(); var ys = new List<float>(); var zs = new List<float>();
                for (int i = 0; i < verts.Length; i++)
                {
                    var w = weights[i];
                    int top = w.boneIndex0; float tw = w.weight0;
                    if (w.weight1 > tw) { top = w.boneIndex1; tw = w.weight1; }
                    if (w.weight2 > tw) { top = w.boneIndex2; tw = w.weight2; }
                    if (w.weight3 > tw) { top = w.boneIndex3; }
                    if (top != bi) continue;
                    xs.Add(verts[i].x); ys.Add(verts[i].y); zs.Add(verts[i].z);
                }
                if (xs.Count < 50) continue;
                Vector2 Span(List<float> v) { v.Sort(); return new Vector2(v[(int)(v.Count * 0.03f)], v[(int)(v.Count * 0.97f)]); }
                Vector2 sx = Span(xs), sy = Span(ys), sz = Span(zs);
                // the dome in the mesh's own (bind pose) space, model up = +y
                float rim = sy.x + spec.seat * (sy.y - sy.x);
                var centre = new Vector3((sx.x + sx.y) / 2, rim, (sz.x + sz.y) / 2);
                var radii = new Vector3((sx.y - sx.x) / 2 * spec.pad, (sy.y - rim) * spec.pad, (sz.y - sz.x) / 2 * spec.pad);
                var dome = domeMesh = Ellipsoid(centre, radii, spec.under, mesh.bindposes[bi]);
                var go = new GameObject("glass_dome");
                go.transform.SetParent(smr.bones[bi], false); // (bone space: the bind pose's matrix took it there)
                go.AddComponent<MeshFilter>().sharedMesh = dome;
                domeLid = go.transform;
                domeHinge = mesh.bindposes[bi].MultiplyPoint3x4(centre + new Vector3(0, 0, -radii.z));
                domeAxis = mesh.bindposes[bi].MultiplyVector(Vector3.right).normalized;
                var mr = go.AddComponent<MeshRenderer>();
                var sh = Shader.Find("BrawlCircuit/Bubble");
                if (domeMat == null)
                {
                    domeMat = sh != null ? new Material(sh) : Mats.Unlit(spec.color);
                    domeMat.SetColor("_Color", spec.color);
                    if (domeMat.HasProperty("_RimPower")) domeMat.SetFloat("_RimPower", spec.rim);
                }
                mr.sharedMaterial = domeMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                return;
            }
            Debug.LogWarning("[BrawlCircuit] No vertices on bone " + spec.bone + " for the glass dome");
        }

        // The top of an ellipsoid (radii x / height / z), from `under` of its height below its middle (0: the top half; Darwin's
        // bowl goes on down past its widest line to the collar), carried into bone space by `toBone`.
        static Mesh Ellipsoid(Vector3 c, Vector3 r, float under, Matrix4x4 toBone, int rings = 12, int segs = 32)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float th = Mathf.Lerp(-Mathf.Asin(Mathf.Clamp(under, 0f, 0.95f)), Mathf.PI / 2, i / (float)rings), cy = Mathf.Cos(th), sy = Mathf.Sin(th);
                for (int j = 0; j <= segs; j++)
                {
                    float ph = j / (float)segs * Mathf.PI * 2;
                    var u = new Vector3(Mathf.Cos(ph) * cy, sy, Mathf.Sin(ph) * cy);
                    var p = c + Vector3.Scale(u, r);
                    var nn = new Vector3(u.x / r.x, u.y / r.y, u.z / r.z).normalized;
                    v.Add(toBone.MultiplyPoint3x4(p));
                    n.Add(toBone.MultiplyVector(nn).normalized);
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a = i * (segs + 1) + j, b = a + 1, cc = a + segs + 1, d = cc + 1;
                    t.Add(a); t.Add(cc); t.Add(d);
                    t.Add(a); t.Add(d); t.Add(b);
                }
            // facing out whichever way the space turned: the first side triangle's winding against its normal
            int k = 0;
            var face = Vector3.Cross(v[t[k + 1]] - v[t[k]], v[t[k + 2]] - v[t[k]]);
            if (Vector3.Dot(face, n[t[k]]) < 0)
                for (int q = 0; q < t.Count; q += 3) { int s = t[q + 1]; t[q + 1] = t[q + 2]; t[q + 2] = s; }
            var m = new Mesh { name = "glass_dome" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
