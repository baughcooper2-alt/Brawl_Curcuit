// =============================================================================
// FighterView.Scourge.cs - Scourge's own touches on his model (CharacterDef.anchor):
//   * The anchor is in his fist while he's Home. Out on its chain, or run over the side with somebody on it (keelhaul), it's drawn
//     by ProjectilesView.Scourge.cs instead. It strikes as a weapon; without it his long arms and his other tentacles do.
//   * Walking or running with it down, its lowest point scrapes along the floor (AnchorDrag): faint grit and a scratch
//     (EffectsView.Scourge.cs) and a very quiet scrape (sounds.json "drag").
//   * Its engraving glows: a slow breath in his hand, bright on a blow, brighter still the longer a smash is held.
//   * Camouflage (his left taunt): all of him but the hat goes the colour of the floor.
//   * His Final Smash: over the back of the stage and down into the sea, gone while the Kraken's up, and back the way he went.
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        const float GlowHeld = 0.9f, GlowBreath = 0.25f, GlowBlow = 3.4f, GlowCharged = 5.5f;
        const int Keelhauled = 98;                    // the frame the anchor's back in his hand
        const int CamoFrom = 26, CamoFor = 96;        // tauntLeft's "camouflage"
        const int DiveFrom = 24, DiveTo = 69, BackBy = 16;
        static readonly int GlowAmtId = Shader.PropertyToID("_GlowAmt"), PaintId = Shader.PropertyToID("_Paint");
        static readonly string[] HatBones = { "hat", "plume" };
        static readonly string[,] ScourgeLimbs =
        {
            { "lobe5.l", "lowerarm.l" }, { "lobe5.r", "lowerarm.r" }, { "toes.l", "lowerleg.l" }, { "toes.r", "lowerleg.r" },
            { "tent1_8", "tent1_5" }, { "tent2_8", "tent2_5" }, { "tent3_8", "tent3_5" }, { "tent4_8", "tent4_5" },
        };

        public static Color FloorColour = new Color(0.36f, 0.33f, 0.3f); // the stage's (GameLoop)

        bool anchorGone;                              // it isn't in his hand
        float glow = GlowHeld, camo;
        List<Material> anchorMats, camoMats;

        string[,] Limbs => def.anchor != null ? ScourgeLimbs : LimbBones;

        static bool AnchorElsewhere(Fighter f) => f.anchorOut || (f.state == FState.THROW && f.move == "keelhaul" && f.stateFrame <= Keelhauled);

        void ScourgeLook(Fighter f, float time, float dtFrames)
        {
            if (def.anchor == null || body == null) return;
            if (camoMats == null) SortMaterials();
            var mv = f.move != null && Swinging(f.state) ? def.Move(f.move) : null;
            float want = GlowHeld + GlowBreath * Mathf.Sin(time * 1.9f);
            if (mv != null && f.charging) want = Mathf.Lerp(GlowBlow * 0.6f, GlowCharged, (float)mv.ChargeFraction(f.chargeFrames)) + 0.5f * Mathf.Sin(time * 34);
            else if (mv != null && mv.hitboxes.Count > 0)
            {
                int first = int.MaxValue, last = 0;
                foreach (var hb in mv.hitboxes) { first = Mathf.Min(first, hb.start); last = Mathf.Max(last, hb.end); }
                if (f.stateFrame >= first - 8 && f.stateFrame <= last + 2) want = GlowBlow;
            }
            glow = Mathf.Lerp(glow, want, 1 - Mathf.Pow(want > glow ? 0.6f : 0.86f, dtFrames));
            foreach (var m in anchorMats) m.SetFloat(GlowAmtId, glow);

            bool blending = f.state == FState.ATTACK && f.move == "tauntLeft" && f.stateFrame >= CamoFrom && f.stateFrame <= CamoFrom + CamoFor;
            float was = camo;
            camo = Mathf.MoveTowards(camo, blending ? 1 : 0, dtFrames / 9f);
            if (camo > 0 || was > 0)
                foreach (var m in camoMats) m.SetColor(PaintId, new Color(FloorColour.r, FloorColour.g, FloorColour.b, 0.94f * Mathf.SmoothStep(0, 1, camo)));
        }

        // --- The anchor dragged along the floor ----------------------------------------------------------------------------
        Vector3[] anchorRim; // its outermost points, in its own space (it never bends)

        // Where it scrapes along the floor now (world), as it's drawn: null when it's off the floor, or he isn't going anywhere.
        public Vector3? AnchorDrag(Fighter f)
        {
            if (def.anchor == null || puppet || attached.Count == 0 || AnchorElsewhere(f) || !f.grounded || f.hitlag > 0
                || f.state != FState.WALK && f.state != FState.RUN || Mathf.Abs((float)f.vx) < 0.05f) return null;
            var t = attached[0].go.transform;
            anchorRim ??= Rim(t);
            var low = new Vector3(0, float.MaxValue, 0);
            foreach (var p in anchorRim)
            {
                var at = t.TransformPoint(p);
                if (at.y < low.y) low = at;
            }
            float floor = holder.position.y;
            if (low.y - floor > 0.03f * (float)def.height * holder.lossyScale.y) return null;
            low.y = floor;
            return low;
        }

        static Vector3[] Rim(Transform t)
        {
            var far = new Dictionary<Vector3, (float d, Vector3 p)>();
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var p = t.InverseTransformPoint(mf.transform.TransformPoint(v));
                    for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
                    {
                        var way = new Vector3(x, y, z);
                        float d = Vector3.Dot(p, way);
                        if (way != Vector3.zero && (!far.TryGetValue(way, out var was) || d > was.d)) far[way] = (d, p);
                    }
                }
            var rim = new HashSet<Vector3>();
            foreach (var v in far.Values) rim.Add(v.p);
            var list = new Vector3[rim.Count];
            rim.CopyTo(list);
            return list;
        }

        // The anchor's materials, and everything's but the hat's: the hat gets one of its own, cut out of his skin by its bones.
        void SortMaterials()
        {
            anchorMats = new List<Material>();
            camoMats = new List<Material>();
            foreach (var (go, _) in attached) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) anchorMats.AddRange(r.sharedMaterials);
            camoMats.AddRange(anchorMats);
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                camoMats.AddRange(smr.sharedMaterials);
                var hat = new bool[smr.bones.Length];
                bool any = false;
                for (int i = 0; i < hat.Length; i++)
                    foreach (var h in HatBones) if (smr.bones[i] != null && smr.bones[i].name.StartsWith(h)) hat[i] = any = true;
                if (!any || smr.sharedMesh.subMeshCount != 1) continue;
                var mesh = Object.Instantiate(smr.sharedMesh);
                var weights = mesh.boneWeights;
                List<int> his = new List<int>(), hats = new List<int>();
                var tris = mesh.triangles;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    var to = hat[weights[tris[i]].boneIndex0] && hat[weights[tris[i + 1]].boneIndex0] && hat[weights[tris[i + 2]].boneIndex0] ? hats : his;
                    to.Add(tris[i]);
                    to.Add(tris[i + 1]);
                    to.Add(tris[i + 2]);
                }
                if (hats.Count == 0) { Object.Destroy(mesh); continue; }
                mesh.subMeshCount = 2;
                mesh.SetTriangles(his, 0);
                mesh.SetTriangles(hats, 1);
                var own = new Material(smr.sharedMaterial);
                mats.Add(own);
                smr.sharedMesh = mesh;
                smr.sharedMaterials = new[] { smr.sharedMaterial, own };
            }
        }

        // Off the back of the stage and under, or up out of the sea again (added to where the sim has him).
        Vector3 DiveOffset(Fighter f)
        {
            if (def.kraken == null || f.state != FState.SPECIAL) return Vector3.zero;
            if (f.move == "breaker" && f.stateFrame >= DiveFrom)
            {
                float u = Mathf.Clamp01((f.stateFrame + subFrame - DiveFrom) / (DiveTo - DiveFrom));
                return new Vector3(0, 95 * u - 330 * u * u, 90 * Mathf.Sin(Mathf.Min(1, u * 1.5f) * Mathf.PI * 0.5f));
            }
            if (f.move == def.kraken.back && f.stateFrame <= BackBy)
            {
                float u = Mathf.Clamp01((f.stateFrame + subFrame) / BackBy), left = 1 - u;
                return new Vector3(0, -105 * left * left + 14 * Mathf.Sin(u * Mathf.PI), 80 * left);
            }
            return Vector3.zero;
        }
    }
}
