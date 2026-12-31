// =============================================================================
// ProjectilesView.Morana.cs - what Morana throws: globs of resin that stick to the first thing they meet, glow brighter and quicker and go up
// (EffectsView.Morana.cs has the splash), and the glass of her barrel after her Final Smash.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class ProjectilesView
    {
        static bool MoranaShot(string visual) => visual != null && visual.StartsWith("morana_");
        static Mesh morGlass;

        // A splinter of the barrel: a long three-sided sliver.
        static Mesh MorGlass()
        {
            if (morGlass != null) return morGlass;
            var p = new[] { new Vector3(0, 1.5f, 0), new Vector3(-0.55f, -0.7f, 0.18f), new Vector3(0.62f, -0.4f, 0.1f), new Vector3(0.05f, -0.3f, -0.28f) };
            var t = new[] { 0, 2, 3, 0, 3, 1, 3, 2, 1, 0, 1, 2 };
            var v = new Vector3[t.Length];
            for (int i = 0; i < t.Length; i++) { v[i] = p[t[i]]; t[i] = i; }
            morGlass = new Mesh { name = "morana glass", vertices = v, triangles = t };
            morGlass.RecalculateNormals();
            return morGlass;
        }

        void CreateMorana(Entry e, Projectile p)
        {
            e.model = new GameObject("model").transform;
            e.model.SetParent(e.go.transform, false);
            if (e.visual == "morana_shard")
            {
                e.model.gameObject.AddComponent<MeshFilter>().sharedMesh = MorGlass();
                e.core = Mats.Toon(EffectsView.MorGold, null, 0);
                e.core.SetColor("_Emission", new Color(0.45f, 0.38f, 0.08f));
                e.model.gameObject.AddComponent<MeshRenderer>().sharedMaterial = e.core;
                AddTrail(e.go, new Color(1f, 0.95f, 0.5f, 0.55f), new Color(1f, 0.85f, 0.1f, 0), 0.14f, 1.6f, 0, true);
                return;
            }
            e.core = Mats.Toon(EffectsView.MorResin, null, 0.004f);
            e.core.SetFloat("_Spec", 0.8f);
            e.core.SetFloat("_Gloss", 40);
            // one big drop and three running into it, so it's never a plain ball
            foreach (var (at, size) in new[] { (Vector3.zero, 1.9f), (new Vector3(0.62f, -0.34f, 0), 1.15f), (new Vector3(-0.58f, -0.40f, 0.1f), 1.05f), (new Vector3(-0.1f, 0.62f, 0), 0.95f) })
            {
                var drop = Mats.Primitive(PrimitiveType.Sphere, e.model, e.core).transform;
                drop.localPosition = at;
                drop.localScale = Vector3.one * size;
            }
            if (p.id == "resin") AddTrail(e.go, new Color(1f, 0.92f, 0.25f, 0.6f), new Color(1f, 0.90f, 0.15f, 0), 0.12f, e.r * 1.2f, 0, true);
        }

        // True: this shot is one of hers, placed.
        bool UpdateMorana(Entry e, Projectile p, ProjectileDef pd, float x, float y, Vector2 vel, float alpha)
        {
            if (!MoranaShot(e.visual)) return false;
            float age = p.age + alpha, fast = Mathf.Clamp01(vel.magnitude / 2);
            e.go.transform.localPosition = new Vector3(x, y, -1.5f);
            float along = vel.sqrMagnitude > 1e-4f ? Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90 : 0;
            if (e.visual == "morana_shard")
            {
                e.model.localScale = Vector3.one * 1.9f * Mathf.Clamp01((pd.life - age) / 10);
                e.model.localRotation = Quaternion.Euler(0, 0, along) * Quaternion.Euler(0, age * 21 + p.uid * 40, 0);
                return true;
            }
            // stuck, it sags; from two seconds in it glows, quicker and quicker until it goes (the rules' three seconds)
            float hot = Mathf.InverseLerp(pd.life - 60, pd.life, age), beat = hot > 0 ? 0.5f + 0.5f * Mathf.Sin(hot * hot * 46 + hot * 12) : 0;
            float sag = fast < 0.05f ? 0.12f + 0.04f * Mathf.Sin(age * 0.12f) : 0, swell = 1 + 0.10f * hot + 0.14f * beat * hot;
            e.model.localRotation = Quaternion.Euler(0, 0, fast > 0.05f ? along : 0);
            e.model.localScale = new Vector3(1 - 0.22f * fast + sag, 1 + 0.34f * fast - sag, 1) * e.r * 0.62f * swell * Mathf.Clamp01((age + 2) / 4);
            e.core.SetColor("_Emission", Color.Lerp(new Color(0.24f, 0.11f, 0), new Color(1f, 0.86f, 0.35f), beat * (0.4f + 0.6f * hot)));
            if (p.age != e.lastAge)
            {
                e.lastAge = p.age;
                if (p.age % 14 == 5 && fast < 0.05f) effects.Droplets(x, y - e.r * 0.6f, EffectsView.MorResin, 1, Vector2.down, 0.2f, 0.2f, 0.5f, 22); // (it runs)
            }
            return true;
        }
    }
}
