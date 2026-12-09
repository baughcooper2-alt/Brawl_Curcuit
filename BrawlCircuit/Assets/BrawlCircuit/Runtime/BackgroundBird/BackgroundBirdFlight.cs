using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlCircuit.BackgroundBird
{
    // Bird art is loaded as ordinary Texture2D assets; no sprite slicing or .meta editing is needed.
    public sealed class BackgroundBirdFlight : MonoBehaviour
    {
        public Camera TargetCamera;
        [Min(1f)] public float FramesPerSecond = 12f;
        public float BackgroundDepth = 320f;
        [Range(0.01f, 0.15f)] public float HeightOnScreen = 0.055f;
        public Vector2 FlightSeconds = new Vector2(10f, 15f);
        public Vector2 QuietSeconds = new Vector2(8f, 18f);
        public Vector2 VerticalScreenRange = new Vector2(0.64f, 0.83f);
        public bool FlyAcrossScreen = true;
        public int SortingOrder = -20;

        // Landing (Brown Town's UFO): now and then a pass flies in to a perch on something drawn in the set, sits there a
        // moment (its wings-down frame, breathing, glancing about) and flies off the other side. PerchAt is a point as seen
        // on the fighters' plane (z 0 in PerchSpace); the bird is drawn PerchDepth behind it, lined up from the camera like
        // SceneryStage's art cards, PerchSize units tall (as on that plane).
        public bool Perch;
        public Transform PerchSpace;
        public Vector2 PerchAt;
        public float PerchDepth = 86f, PerchSize = 26f, PerchChance = 0.5f;
        public Vector2 PerchSeconds = new Vector2(4f, 7f);
        public int PerchFrame = 4;
        const float LandSeconds = 3.6f, LeaveSeconds = 3f, FeetBelowCentre = 0.4f;
        int mode;            // 0 crossing, 1 flying in to land, 2 perched, 3 flying off
        float modeT, sitFor, glanceT;
        Vector3 fromEq, toEq;

        Sprite[] frames;
        SpriteRenderer bird;
        Transform visual;
        float clock, wait, progress, duration, lane;
        bool active, leftToRight;

        void OnEnable()
        {
            if (frames == null && !LoadFrames()) { enabled = false; return; }
            if (!visual)
            {
                visual = new GameObject("Bird visual").transform;
                visual.SetParent(transform, false);
                bird = visual.gameObject.AddComponent<SpriteRenderer>();
                bird.shadowCastingMode = ShadowCastingMode.Off;
                bird.receiveShadows = false;
                bird.sortingOrder = SortingOrder;
            }
            clock = 0f;
            wait = 0.5f;
            active = !FlyAcrossScreen;
            bird.enabled = !FlyAcrossScreen;
            if (active) BeginPass();
        }

        bool LoadFrames()
        {
            var textures = Resources.LoadAll<Texture2D>("BackgroundBird/Frames");
            Array.Sort(textures, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (textures.Length != 8)
            {
                Debug.LogError("Background bird needs its 8 PNGs in Resources/BackgroundBird/Frames.", this);
                return false;
            }
            frames = new Sprite[textures.Length];
            for (int i = 0; i < textures.Length; i++)
            {
                var t = textures[i];
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                frames[i] = Sprite.Create(t, new Rect(0, 0, t.width, t.height),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                frames[i].name = "Background bird frame " + i;
            }
            return true;
        }

        static float Range(Vector2 r) { return UnityEngine.Random.Range(Mathf.Max(0.1f, r.x), Mathf.Max(r.x + 0.1f, r.y)); }

        void BeginPass()
        {
            progress = 0f;
            duration = Range(FlightSeconds);
            lane = UnityEngine.Random.Range(VerticalScreenRange.x, VerticalScreenRange.y);
            leftToRight = !FlyAcrossScreen || UnityEngine.Random.value >= 0.5f;
            mode = Perch && PerchSpace && UnityEngine.Random.value < PerchChance ? 1 : 0;
            modeT = 0f;
            fromEq = toEq = Vector3.zero;
            active = true;
            bird.enabled = true;
            // Source art faces right. Reverse the sprite for a leftward crossing.
            bird.flipX = !leftToRight;
        }

        bool PointOnDepthPlane(Camera cam, float vx, float vy, out Vector3 point)
        {
            return PointOnPlaneZ(cam, vx, vy, transform.position.z + BackgroundDepth, out point);
        }

        static bool PointOnPlaneZ(Camera cam, float vx, float vy, float planeZ, out Vector3 point)
        {
            var ray = cam.ViewportPointToRay(new Vector3(vx, vy, 0f));
            if (Mathf.Abs(ray.direction.z) < 0.0001f) { point = default(Vector3); return false; }
            float t = (planeZ - ray.origin.z) / ray.direction.z;
            if (t <= 0f) { point = default(Vector3); return false; }
            point = ray.origin + ray.direction * t;
            return true;
        }

        void LateUpdate()
        {
            var cam = TargetCamera ? TargetCamera : Camera.main;
            if (!cam || frames == null || !bird) { if (bird) bird.enabled = false; return; }
            clock += Time.deltaTime;
            bird.sprite = frames[(int)(clock * Mathf.Max(1f, FramesPerSecond)) % frames.Length];
            if (!active)
            {
                wait -= Time.deltaTime;
                if (wait <= 0f) BeginPass();
                else return;
            }
            if (mode != 0) { Landing(cam); return; }
            if (FlyAcrossScreen)
            {
                progress += Time.deltaTime / Mathf.Max(0.1f, duration);
                if (progress >= 1f)
                {
                    active = false;
                    bird.enabled = false;
                    wait = Range(QuietSeconds);
                    return;
                }
            }
            float vx = FlyAcrossScreen ? Mathf.Lerp(-0.15f, 1.15f, leftToRight ? progress : 1f - progress) : 0.5f;
            float vy = FlyAcrossScreen ? lane + Mathf.Sin(clock * 1.1f) * 0.008f : 0.5f;
            Vector3 at, low, high;
            if (!PointOnDepthPlane(cam, vx, vy, out at) ||
                !PointOnDepthPlane(cam, vx, vy - HeightOnScreen * 0.5f, out low) ||
                !PointOnDepthPlane(cam, vx, vy + HeightOnScreen * 0.5f, out high))
            { bird.enabled = false; return; }
            bird.enabled = true;
            visual.position = at;
            visual.rotation = cam.transform.rotation;
            float scale = Vector3.Distance(low, high) / Mathf.Max(0.001f, bird.sprite.bounds.size.y);
            var parentScale = transform.lossyScale;
            visual.localScale = new Vector3(scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
        }

        // A point just off screen (viewport vx, vy) on the perch's plane, in PerchSpace.
        Vector3 OffScreen(Camera cam, float vx, float vy)
        {
            float z0 = PerchSpace.TransformPoint(Vector3.zero).z;
            if (!PointOnPlaneZ(cam, vx, vy, z0, out var w)) return new Vector3(PerchAt.x + (vx < 0.5f ? -900f : 900f), PerchAt.y + 200f, 0f);
            var l = PerchSpace.InverseTransformPoint(w);
            return new Vector3(l.x, l.y, 0f);
        }

        void Landing(Camera cam)
        {
            float dt = Time.deltaTime;
            modeT += dt;
            var perch = new Vector3(PerchAt.x, PerchAt.y + PerchSize * FeetBelowCentre, 0f);
            Vector3 eq;
            if (mode == 1)
            {
                if (modeT <= dt) fromEq = OffScreen(cam, leftToRight ? -0.12f : 1.12f, lane);
                float k = Mathf.Clamp01(modeT / LandSeconds);
                float e = 1f - (1f - k) * (1f - k);                       // (slowing as it comes in)
                eq = Vector3.Lerp(fromEq, perch, e);
                eq.y += Mathf.Sin(k * Mathf.PI) * PerchSize * 1.5f;      // (a swoop down onto it)
                bird.flipX = fromEq.x > perch.x;
                if (k >= 1f) { mode = 2; modeT = 0f; sitFor = Range(PerchSeconds); glanceT = 1.2f; }
            }
            else if (mode == 2)
            {
                bird.sprite = frames[Mathf.Clamp(PerchFrame, 0, frames.Length - 1)];
                eq = perch + new Vector3(0f, Mathf.Abs(Mathf.Sin(modeT * 2.4f)) * PerchSize * 0.03f, 0f);   // (breathing)
                glanceT -= dt;
                if (glanceT <= 0f) { bird.flipX = !bird.flipX; glanceT = UnityEngine.Random.Range(0.9f, 2.2f); }   // (glancing about)
                if (modeT >= sitFor)
                {
                    mode = 3; modeT = 0f;
                    bool right = UnityEngine.Random.value >= 0.5f;
                    toEq = OffScreen(cam, right ? 1.15f : -0.15f, Mathf.Min(0.95f, lane + 0.08f));
                    bird.flipX = !right;
                }
            }
            else
            {
                float k = Mathf.Clamp01(modeT / LeaveSeconds);
                eq = Vector3.Lerp(perch, toEq, k * k);                    // (a hop off, then away faster)
                eq.y += Mathf.Sin(Mathf.Min(1f, k * 3f) * Mathf.PI * 0.5f) * PerchSize * 0.8f;
                if (k >= 1f) { mode = 0; active = false; bird.enabled = false; wait = Range(QuietSeconds); return; }
            }
            // drawn PerchDepth behind the fighters' plane, lined up from the camera with where it is on that plane
            var w = PerchSpace.TransformPoint(eq);
            float depthZ = PerchSpace.TransformPoint(new Vector3(0f, 0f, PerchDepth)).z, cz = cam.transform.position.z;
            float f = Mathf.Abs(w.z - cz) > 0.001f ? (depthZ - cz) / (w.z - cz) : 1f;
            bird.enabled = true;
            visual.position = cam.transform.position + (w - cam.transform.position) * f;
            visual.rotation = cam.transform.rotation;
            float size = PerchSize * f * PerchSpace.lossyScale.y;
            float scale = size / Mathf.Max(0.001f, bird.sprite.bounds.size.y);
            var parentScale = transform.lossyScale;
            visual.localScale = new Vector3(scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
        }

        void OnDisable() { if (bird) bird.enabled = false; }

        void OnDestroy()
        {
            if (frames == null) return;
            foreach (var frame in frames)
                if (frame) { if (Application.isPlaying) Destroy(frame); else DestroyImmediate(frame); }
        }
    }
}
