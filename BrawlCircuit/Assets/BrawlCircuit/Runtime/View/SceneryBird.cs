using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // The owner's flying bird (Brown Town: scenery "spriteBird"), drawn by the stage itself like its other cards: a quad
    // wearing its 8 flap frames (backdrops/bgbird_00..07, the same art as Resources/BackgroundBird), stepped from
    // SceneryStage.Update with the match camera. It crosses the upper background on and off screen at "depth"; with
    // "perch" it now and then swoops down to land on a point of the set (the top of the UFO, a point as seen on the
    // fighters' plane, drawn "perchDepth" behind it and lined up from the camera like the art cards), sits a moment
    // (its wings-down frame, breathing, glancing about) and flies off.
    public class SceneryBird
    {
        readonly Transform t;
        readonly Material mat;
        readonly Texture2D[] frames;
        readonly Transform space;
        readonly float depth, height, fps = 12;
        readonly Vector2 flight, quiet, perchSeconds;
        readonly bool perch;
        readonly Vector2 perchAt;
        readonly float perchDepth, perchSize, perchChance;
        const int PerchFrame = 4;
        const float LandSeconds = 3.6f, LeaveSeconds = 3f, FeetBelowCentre = 0.4f;
        readonly System.Random rng = new System.Random(5);

        float clock, wait = 1.5f, progress, duration, lane, modeT, sitFor, glanceT;
        bool active, leftToRight, flip;
        int mode; // 0 crossing, 1 flying in to land, 2 perched, 3 flying off
        Vector3 fromEq, toEq;

        public SceneryBird(Transform root, Material m, Texture2D[] frames, object cfg)
        {
            space = root;
            mat = m;
            this.frames = frames;
            depth = (float)Json.Num(cfg, "depth", 320);
            height = (float)Json.Num(cfg, "height", 0.06);
            flight = Pair(cfg, "flight", new Vector2(10, 15));
            quiet = Pair(cfg, "quiet", new Vector2(8, 18));
            var pa = Json.Arr(cfg, "perch");
            perch = pa != null;
            if (perch) perchAt = new Vector2((float)(double)pa[0], (float)(double)pa[1]);
            perchDepth = (float)Json.Num(cfg, "perchDepth", 86);
            perchSize = (float)Json.Num(cfg, "perchSize", 26);
            perchChance = (float)Json.Num(cfg, "perchChance", 0.5);
            perchSeconds = Pair(cfg, "perchSeconds", new Vector2(4, 7));

            var mesh = new Mesh { name = "Sprite bird" };
            mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
            var go = new GameObject("Sprite bird");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            t = go.transform;
            go.SetActive(false);
        }

        static Vector2 Pair(object o, string key, Vector2 fallback)
        {
            var a = Json.Arr(o, key);
            return a != null && a.Count == 2 ? new Vector2((float)(double)a[0], (float)(double)a[1]) : fallback;
        }

        float R(Vector2 r) => Mathf.Lerp(Mathf.Max(0.1f, r.x), Mathf.Max(r.x + 0.1f, r.y), (float)rng.NextDouble());

        static bool OnPlaneZ(Camera cam, float vx, float vy, float planeZ, out Vector3 p)
        {
            var ray = cam.ViewportPointToRay(new Vector3(vx, vy, 0));
            p = default;
            if (Mathf.Abs(ray.direction.z) < 1e-4f) return false;
            float k = (planeZ - ray.origin.z) / ray.direction.z;
            if (k <= 0) return false;
            p = ray.origin + ray.direction * k;
            return true;
        }

        void Begin()
        {
            progress = 0;
            modeT = 0;
            duration = R(flight);
            lane = Mathf.Lerp(0.64f, 0.83f, (float)rng.NextDouble());
            leftToRight = rng.NextDouble() >= 0.5;
            mode = perch && rng.NextDouble() < perchChance ? 1 : 0;
            active = true;
        }

        void End()
        {
            active = false;
            mode = 0;
            wait = R(quiet);
            t.gameObject.SetActive(false);
        }

        public void Step(float dt, Camera cam)
        {
            if (cam == null || frames == null || frames.Length == 0) return;
            clock += dt;
            if (!active)
            {
                wait -= dt;
                if (wait > 0) return;
                Begin();
            }
            var tex = frames[(int)(clock * fps) % frames.Length];
            if (mode == 0)
            {
                progress += dt / Mathf.Max(0.1f, duration);
                if (progress >= 1) { End(); return; }
                float vx = Mathf.Lerp(-0.15f, 1.15f, leftToRight ? progress : 1 - progress);
                float vy = lane + Mathf.Sin(clock * 1.1f) * 0.008f;
                float planeZ = space.TransformPoint(Vector3.zero).z + depth;
                if (!OnPlaneZ(cam, vx, vy, planeZ, out var at) || !OnPlaneZ(cam, vx, vy - height / 2, planeZ, out var lo) ||
                    !OnPlaneZ(cam, vx, vy + height / 2, planeZ, out var hi)) { t.gameObject.SetActive(false); return; }
                flip = !leftToRight;
                Show(cam, at, Vector3.Distance(lo, hi), tex);
                return;
            }
            modeT += dt;
            var perchPt = new Vector3(perchAt.x, perchAt.y + perchSize * FeetBelowCentre, 0);
            Vector3 eq;
            if (mode == 1)
            {
                if (modeT <= dt) fromEq = OffScreen(cam, leftToRight ? -0.12f : 1.12f, lane);
                float k = Mathf.Clamp01(modeT / LandSeconds);
                eq = Vector3.Lerp(fromEq, perchPt, 1 - (1 - k) * (1 - k));   // (slowing as it comes in)
                eq.y += Mathf.Sin(k * Mathf.PI) * perchSize * 1.5f;           // (a swoop down onto it)
                flip = fromEq.x > perchPt.x;
                if (k >= 1) { mode = 2; modeT = 0; sitFor = R(perchSeconds); glanceT = 1.2f; }
            }
            else if (mode == 2)
            {
                tex = frames[Mathf.Min(PerchFrame, frames.Length - 1)];
                eq = perchPt + new Vector3(0, Mathf.Abs(Mathf.Sin(modeT * 2.4f)) * perchSize * 0.03f, 0); // (breathing)
                glanceT -= dt;
                if (glanceT <= 0) { flip = !flip; glanceT = Mathf.Lerp(0.9f, 2.2f, (float)rng.NextDouble()); } // (glancing about)
                if (modeT >= sitFor)
                {
                    mode = 3; modeT = 0;
                    bool right = rng.NextDouble() >= 0.5;
                    toEq = OffScreen(cam, right ? 1.15f : -0.15f, Mathf.Min(0.95f, lane + 0.08f));
                    flip = !right;
                }
            }
            else
            {
                float k = Mathf.Clamp01(modeT / LeaveSeconds);
                eq = Vector3.Lerp(perchPt, toEq, k * k);   // (a hop off, then away faster)
                eq.y += Mathf.Sin(Mathf.Min(1, k * 3) * Mathf.PI * 0.5f) * perchSize * 0.8f;
                if (k >= 1) { End(); return; }
            }
            // drawn perchDepth behind the fighters' plane, lined up from the camera with where it is on that plane
            var w = space.TransformPoint(eq);
            var cp = cam.transform.position;
            float dz = space.TransformPoint(new Vector3(0, 0, perchDepth)).z;
            float f = Mathf.Abs(w.z - cp.z) > 1e-3f ? (dz - cp.z) / (w.z - cp.z) : 1;
            Show(cam, cp + (w - cp) * f, perchSize * f * space.lossyScale.y, tex);
        }

        // a point just off screen (viewport vx, vy) on the fighters' plane, in the stage's space
        Vector3 OffScreen(Camera cam, float vx, float vy)
        {
            float z0 = space.TransformPoint(Vector3.zero).z;
            if (!OnPlaneZ(cam, vx, vy, z0, out var w)) return new Vector3(perchAt.x + (vx < 0.5f ? -900 : 900), perchAt.y + 200, 0);
            var l = space.InverseTransformPoint(w);
            return new Vector3(l.x, l.y, 0);
        }

        void Show(Camera cam, Vector3 at, float size, Texture2D tex)
        {
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            mat.mainTexture = tex;
            t.position = at;
            t.rotation = cam.transform.rotation;
            var ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(size * (flip ? -1 : 1) / Mathf.Max(1e-4f, Mathf.Abs(ps.x)), size / Mathf.Max(1e-4f, Mathf.Abs(ps.y)), 1);
        }
    }
}
