// =============================================================================
// ContactShadows.cs - a soft dark disc on the floor under each fighter, so they read as standing on the stage rather
// than floating over it (the real sun shadow is too faint and too far away at match camera distance). The disc sits on
// the highest surface under the fighter, and shrinks and fades as they rise above it: in the air it still shows where
// they will land. Made by GameLoop with the fighters' views, under the same root, updated after them each frame.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class ContactShadows
    {
        const float Lift = 0.25f;        // above the surface (units), with the shader's depth offset: no flicker on the deck
        const float Size = 0.62f;        // the disc's width against the fighter's height
        const float Depth = 1.15f;       // its depth against its width (the camera looks down only a little)
        const float FadeHeights = 3.5f;  // gone by this many of the fighter's heights above the floor
        const float Strength = 0.62f;
        // a stage's look profile (StageLighting): the discs' colour, strength (x the usual) and size (x the usual)
        public static Color StageColor = new Color(0.02f, 0.03f, 0.08f);
        public static float StageStrength = 1, StageSize = 1;

        readonly Transform parent;
        readonly List<MeshRenderer> discs = new List<MeshRenderer>();
        readonly List<Material> mats = new List<Material>();
        static Texture2D falloff;
        static Mesh quad;

        public ContactShadows(Transform parent) { this.parent = parent; }

        public void Update(SimWorld world, List<FighterView> views)
        {
            var stage = world.Stage;
            for (int i = 0; i < views.Count; i++)
            {
                var disc = Disc(i);
                if (disc == null) continue;
                var f = i < world.fighters.Count ? world.fighters[i] : null;
                var view = views[i];
                if (f == null || view == null || view.root == null || !view.root.activeInHierarchy || !f.IsActive)
                {
                    disc.enabled = false;
                    continue;
                }
                var p = view.root.transform.localPosition;
                float h = Mathf.Max(4f, (float)GameData.Character(f.charId).height);
                if (!Floor(stage, p.x, p.y, out float floor))
                {
                    disc.enabled = false;
                    continue;
                }
                float up = Mathf.Max(0, p.y - floor) / (h * FadeHeights);
                float a = Mathf.Clamp01(1 - up);
                if (a <= 0.01f) { disc.enabled = false; continue; }
                disc.enabled = true;
                float w = h * Size * StageSize * Mathf.Lerp(0.55f, 1f, a);
                var t = disc.transform;
                t.localPosition = new Vector3(p.x, floor + Lift, p.z);
                t.localScale = new Vector3(w, 1, w * Depth);
                mats[i].color = new Color(StageColor.r, StageColor.g, StageColor.b, Mathf.Clamp01(Strength * StageStrength * a * a));
            }
            for (int i = views.Count; i < discs.Count; i++) if (discs[i] != null) discs[i].enabled = false;
        }

        // The highest walkable surface under x at or just below y (a little above too: feet sink into a slope).
        static bool Floor(StageDef stage, float x, float y, out float floor)
        {
            float best = float.MinValue;
            bool any = Highest(stage.surfaces, x, y, ref best) | Highest(stage.platforms, x, y, ref best);
            floor = best;
            return any;
        }

        static bool Highest(List<Surface> list, float x, float y, ref float best)
        {
            bool any = false;
            if (list == null) return false;
            foreach (var s in list)
            {
                if (x < s.x1 || x > s.x2) continue;
                float sy = (float)s.YAt(x);
                if (sy > y + 2f || sy <= best) continue;
                best = sy;
                any = true;
            }
            return any;
        }

        MeshRenderer Disc(int i)
        {
            while (discs.Count <= i)
            {
                var shader = Shader.Find("BrawlCircuit/ContactShadow");
                if (shader == null) { discs.Add(null); mats.Add(null); continue; }
                var go = new GameObject("Contact shadow " + discs.Count);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = Quad();
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var m = new Material(shader) { mainTexture = Falloff() };
                r.sharedMaterial = m;
                r.enabled = false;
                discs.Add(r);
                mats.Add(m);
            }
            return discs[i];
        }

        // A flat 1 x 1 square on the floor's plane (x across, z into the screen).
        static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "Contact shadow" };
            quad.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            return quad;
        }

        // Dark in the middle, fading smoothly to nothing at the rim.
        static Texture2D Falloff()
        {
            if (falloff != null) return falloff;
            const int N = 64;
            falloff = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Contact shadow falloff" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float k = Mathf.Clamp01(1 - r);
                    k = k * k * (3 - 2 * k);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(k * 255));
                }
            falloff.SetPixels32(px);
            falloff.Apply();
            return falloff;
        }

        public void Destroy()
        {
            foreach (var d in discs) if (d != null) Object.Destroy(d.gameObject);
            foreach (var m in mats) if (m != null) Object.Destroy(m);
            discs.Clear();
            mats.Clear();
        }
    }
}
