// Charge glints (Smash style, like the purple twinkle off Ike's sword as he draws it back): while a fighter charges a move,
// small sharp star-shaped glints flash round whatever is being charged (a weapon's tip, a fist, a foot: FighterView finds
// it), spiralling in toward it as if the power were gathering there. Stored power, not magic dust:
//   * a sharp twinkle as the charge starts;
//   * then short bursts (never a steady stream), more often, a little bigger and brighter, orbiting tighter and faster the
//     fuller the charge; half the glints are up to twice the size of the rest;
//   * a brighter pulse the moment it's fully charged, then a restrained shimmer while it's held;
//   * each glint lives 4-12 frames: it pops out, turns and is gone.
// Each glint is a bright star in front of a slightly bigger, deeper-coloured one (alpha-blended), so it reads on a bright
// stage as well as a dark one; only the core is additive. Presentation only: FighterView feeds it each frame.
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class ChargeGlints
    {
        class Glint
        {
            public Transform core, rim;
            public float ang, rad0, spin, age, life, size;
            public bool flare; // the start twinkle / full-charge pulse: bigger, with long rays (stretched stars)
            public bool live;
        }

        readonly Transform root;
        readonly List<Glint> pool = new List<Glint>();
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        static Material coreMat, rimMat;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        float nextBurst, owed; // owed: glints due but not yet spawned (bursts average 3/4 of 1-3)
        bool wasOn, wasFull;
        Vector3 at;
        Color color = Color.white;
        float height = 50;

        public ChargeGlints(Transform parent)
        {
            root = new GameObject("Charge glints").transform;
            root.SetParent(parent, false);
            if (coreMat == null) coreMat = Mats.Unlit(Color.white, true);
            if (rimMat == null) rimMat = Mats.Unlit(Color.white, false);
        }

        // on: charging now; point: what's being charged (world); charge: 0..1 (1 = fully charged); c: the fighter's colour
        // for it; bodyHeight: the fighter's height (glints are sized to it).
        public void Step(bool on, Vector3 point, float charge, Color c, float bodyHeight, float dtFrames)
        {
            at = point;
            color = c;
            height = bodyHeight;
            bool full = on && charge >= 0.999f;
            if (on && !wasOn)
            {
                Spawn(0, true, 0.95f, 9);           // the start twinkle
                nextBurst = 6;
            }
            if (full && !wasFull)
            {
                Spawn(0, true, 1.35f, 11);          // the full-charge pulse...
                for (int i = 0; i < 6; i++) Spawn(i * Mathf.PI / 3, false, 0.8f, 8, 1.1f); // ...and a ring of glints closing in
                nextBurst = 10;
            }
            if (on)
            {
                nextBurst -= dtFrames;
                if (nextBurst <= 0)
                {
                    if (full)
                    {
                        Spawn(Random.value * Mathf.PI * 2, false, 0.55f, 7, 0.6f); // restrained shimmer
                        nextBurst = 9;
                    }
                    else
                    {
                        owed += 0.75f * (1 + 2 * charge);
                        int n = Mathf.FloorToInt(owed);
                        owed -= n;
                        for (int i = 0; i < n; i++)
                            Spawn(Random.value * Mathf.PI * 2, false, 0.55f + 0.45f * charge, Mathf.Lerp(12, 6, charge), Mathf.Lerp(1, 0.6f, charge));
                        nextBurst = Mathf.Lerp(13, 5, charge);
                    }
                }
            }
            wasOn = on;
            wasFull = full;
            // released: none new; the ones out finish fast
            float age = on ? dtFrames : dtFrames * 3;
            foreach (var g in pool)
            {
                if (!g.live) continue;
                g.age += age;
                float t = g.age / g.life;
                if (t >= 1)
                {
                    g.live = false;
                    g.core.gameObject.SetActive(false);
                    g.rim.gameObject.SetActive(false);
                    continue;
                }
                Place(g, t, charge);
            }
        }

        // ang: where round the point it starts; flare: a twinkle with rays; size: share of the full glint size; life:
        // frames; orbit: share of the full orbit radius it starts out at.
        void Spawn(float ang, bool flare, float size, float life, float orbit = 0)
        {
            Glint g = null;
            foreach (var p in pool) if (!p.live) { g = p; break; }
            if (g == null)
            {
                if (pool.Count >= 32) return;
                g = new Glint { rim = Make("glint rim", rimMat), core = Make("glint", coreMat) };
                pool.Add(g);
            }
            g.live = true;
            g.flare = flare;
            g.ang = ang;
            g.rad0 = orbit;
            g.spin = (Random.value < 0.5f ? -1 : 1) * Random.Range(0.12f, 0.2f);
            g.age = 0;
            g.life = life;
            // half of them as big as asked, the rest up to twice that
            g.size = size * (Random.value < 0.5f ? 1 : Random.Range(1.3f, 2f));
            g.core.gameObject.SetActive(true);
            g.rim.gameObject.SetActive(true);
        }

        Transform Make(string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = EffectsView.StarMesh();
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.SetActive(false);
            return go.transform;
        }

        void Place(Glint g, float t, float charge)
        {
            float unit = height * 0.035f;
            // spiralling in: faster and tighter the fuller the charge
            float orbitR = height * Mathf.Lerp(0.16f, 0.09f, charge) * g.rad0 * (1 - 0.85f * t);
            float a = g.ang + g.spin * (1 + 1.5f * charge) * g.age;
            var p = at + new Vector3(Mathf.Cos(a) * orbitR, Mathf.Sin(a) * orbitR, -1.5f);
            // pops out to full size in a fifth of its life, then shrinks away
            float pop = t < 0.2f ? 0.4f + 3f * t : 1 - (t - 0.2f) / 0.8f;
            float s = unit * g.size * pop * (g.flare ? 1.9f : 1);
            var rot = Quaternion.Euler(0, 0, 45 * g.age * 0.12f + g.ang * Mathf.Rad2Deg);
            var stretch = g.flare ? new Vector3(1.9f, 0.55f, 1) : Vector3.one; // a twinkle's long rays
            g.rim.localPosition = p + new Vector3(0, 0, 0.05f);
            g.rim.localRotation = rot;
            g.rim.localScale = Vector3.Scale(stretch, new Vector3(s * 1.45f, s * 1.45f, 1));
            g.core.localPosition = p;
            g.core.localRotation = rot;
            g.core.localScale = Vector3.Scale(stretch, new Vector3(s, s, 1));
            float alpha = t < 0.75f ? 1 : (1 - t) * 4;
            var deep = new Color(color.r * 0.7f, color.g * 0.7f, color.b * 0.7f, 0.85f * alpha);
            var hot = Color.Lerp(Color.white, color, Mathf.Min(1, t * 1.6f) * 0.55f); // born white, taking the colour as it goes
            mpb.SetColor(ColorId, deep);
            g.rim.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            mpb.SetColor(ColorId, new Color(hot.r, hot.g, hot.b, alpha));
            g.core.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        }

        // Interrupted (hit, dodge, landing): gone at once.
        public void Clear()
        {
            foreach (var g in pool)
            {
                g.live = false;
                g.core.gameObject.SetActive(false);
                g.rim.gameObject.SetActive(false);
            }
            wasOn = wasFull = false;
            owed = 0;
        }

        public void Destroy() => Object.Destroy(root.gameObject);
    }
}
