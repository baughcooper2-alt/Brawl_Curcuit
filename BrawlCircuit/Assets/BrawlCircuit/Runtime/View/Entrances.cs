// Fighters' own pre-match entrances (data/entrances.json): Naruto dropped off by Gamabunta (EntranceGamabunta.cs), the
// Hollow Knight's quiet moment on a Dirtmouth bench (EntranceBench.cs), Aang dropped off by Appa (EntranceAppa.cs), Jack
// Sparrow swinging in on a ship's rope (EntranceRope.cs), Beast Boy dropped off by Raven (EntranceRaven.cs), Rock Lee out of
// a smoke bomb (EntranceSmokeBomb.cs), Po riding in on his spirit dragon (EntranceDragon.cs), Master Chief dropped off by a
// Falcon (EntranceFalcon.cs), and the rest (one script each, named in entrances.json: Donny's crate, Mike Nolan's camp chair, Big
// Lez's Paint drawing, Peter's chicken fight, Lego Man built brick by brick, Pops' parasol, Frozone's ice slide, Perry's tube, Freddy's
// spotlight, the crewmate's body, Club Penguin's igloo, Jonesy's Battle Bus, Baymax's crash landing, Bill's stone statue,
// Cuphead's thumb blow, Cartman's belly flop, Jake's hoverboard, Mr. Monopoly's limousine, Luxo's hops on the Pixar I, Rick's
// portal...).
// GameLoop starts one when its fighter's turn in the entrances comes (the same order and pacing as the generic drop-in),
// ticks it, lets the fighter's entry line play once they're `ready`, and hands its camera shot to the CameraRig (one
// entrance plays at a time, so they never fight over it). An entrance is presentation only: the sim isn't running, its
// actors are plain models (no hitboxes, no collision, nothing the sim can see), and the fighter is only drawn somewhere
// else (FighterView.entranceOffset) until it puts them back on their spot. Skipped or finished (Finish), everything it made
// (actors, set pieces, lights, loops, materials) is destroyed and the fighter stands on their spot in their stance.
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // data/entrances.json, one entry per fighter: its script and the numbers it reads (N / V2 / Sub: defaults if missing).
    public class EntranceDef
    {
        public string id, script;
        public Dictionary<string, object> o;
        public double N(string key, double fallback) => o.TryGetValue(key, out var v) && v is double d ? d : fallback;
        public float F(string key, float fallback) => (float)N(key, fallback);
        public string S(string key, string fallback = null) => o.TryGetValue(key, out var v) && v is string s ? s : fallback;
        public Vector2 V2(string key, Vector2 fallback) =>
            o.TryGetValue(key, out var v) && v is List<object> a && a.Count >= 2 ? new Vector2((float)(double)a[0], (float)(double)a[1]) : fallback;
        public EntranceDef Sub(string key) =>
            new EntranceDef { id = id, script = script, o = o.TryGetValue(key, out var v) && v is Dictionary<string, object> d ? d : new Dictionary<string, object>() };
        public float Ready => F("ready", 2);
        public float Length => Mathf.Max(Ready, F("length", 3));
    }

    public static class EntranceData
    {
        static Dictionary<string, EntranceDef> all;
        public static Dictionary<string, EntranceDef> All { get { if (all == null) Load(); return all; } }
        public static EntranceDef For(string charId) => charId != null && All.TryGetValue(charId, out var d) ? d : null;
        // How fast every entrance plays (entrances.json "speed": 2 = twice as fast): the scripts and the generic drop-in, its
        // pauses between fighters too. The fighters' entry lines still play whole, at their own pace.
        public static float Speed { get { if (all == null) Load(); return speed; } }
        static float speed = 1;

        public static void Load()
        {
            all = new Dictionary<string, EntranceDef>();
            speed = 1;
            string path = Path.Combine(Application.streamingAssetsPath, "data", "entrances.json");
            if (!File.Exists(path)) return;
            var root = Json.Parse(File.ReadAllText(path));
            speed = Mathf.Max(0.1f, (float)Json.Num(root, "speed", 1));
            var fighters = Json.Obj(root, "fighters");
            if (fighters == null) return;
            foreach (var kv in fighters)
                if (kv.Value is Dictionary<string, object> d)
                    all[kv.Key] = new EntranceDef { id = kv.Key, script = Json.Str(d, "script"), o = d };
        }
    }

    // What an entrance gets to work with.
    public class EntranceContext
    {
        public FighterView view;
        public Fighter fighter;
        public CharacterDef def;
        public Transform stage;              // where its actors go (the fighters' world)
        public EffectsView fx;
        public Camera cam;
        public Func<string, AudioClip> clip; // a sound by id (sounds/<id>.wav)
        public float volume = 1;
        public List<float> others = new List<float>(); // the other fighters' spots (x): set pieces keep clear of them
        public float ledgeL = float.NaN, ledgeR = float.NaN; // the ends of the floor they stand on (its ledges; NaN: none that way)
    }

    public abstract class EntranceScript
    {
        protected readonly EntranceDef d;
        protected readonly EntranceContext c;
        protected readonly float x0, y0, h;   // their spot, their height
        protected readonly int side;          // the way they face on it
        readonly List<GameObject> made = new List<GameObject>();
        readonly List<Material> mats = new List<Material>();
        readonly List<AudioSource> loops = new List<AudioSource>();
        AudioSource oneShots;
        float shake;
        bool finished;
        public float T { get; private set; }
        public float Ready => d.Ready;
        public float Length => d.Length;
        public bool Done => T >= Length;
        public bool IsReady => T >= Ready;
        public string Subtitle { get; protected set; } // a line said with no recording of it: shown at the bottom of the screen (GameUI)

        public static EntranceScript Create(EntranceDef d, EntranceContext c)
        {
            switch (d.script)
            {
                case "clip": return new EntranceClip(d, c);
            }
            return null;
        }

        protected EntranceScript(EntranceDef d, EntranceContext c)
        {
            this.d = d;
            this.c = c;
            x0 = (float)c.fighter.x;
            y0 = (float)c.fighter.y;
            h = (float)c.def.height;
            side = c.fighter.facing >= 0 ? 1 : -1;
            c.view.tagHidden = true;
        }

        public void Tick(float dt)
        {
            if (finished) return;
            T += dt;
            Pose(T, dt);
        }

        // The fighter and everything else at t seconds in.
        protected abstract void Pose(float t, float dt);

        // The shot it wants (CameraRig.Hold: target x, y, distance) and how much: in over camera.leadIn at the start, back to
        // the gameplay camera over camera.out at the end.
        public bool Camera(out Vector3 pose, out float weight)
        {
            var cd = d.Sub("camera");
            pose = Shot(T);
            float lead = cd.F("leadIn", 0.45f), outT = cd.F("out", 0.9f);
            weight = Mathf.SmoothStep(0, 1, Mathf.Clamp01(T / Mathf.Max(0.01f, lead))) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((T - (Length - outT)) / Mathf.Max(0.01f, outT))));
            return !finished && weight > 0;
        }
        protected abstract Vector3 Shot(float t);

        public float TakeShake()
        {
            float s = shake;
            shake = 0;
            return s;
        }
        protected void Shake(float s) => shake = Mathf.Max(shake, s);

        // Skipped, or done: every actor, set piece, loop and material it made gone, the fighter on their spot as they'd stand.
        public void Finish()
        {
            if (finished) return;
            finished = true;
            Cleanup();
            foreach (var go in made) if (go != null) UnityEngine.Object.Destroy(go);
            foreach (var m in mats) if (m != null) UnityEngine.Object.Destroy(m);
            foreach (var a in loops) if (a != null) UnityEngine.Object.Destroy(a.gameObject);
            if (oneShots != null) UnityEngine.Object.Destroy(oneShots.gameObject);
            made.Clear();
            Subtitle = null;
            c.view.ClearEntrance();
        }
        protected virtual void Cleanup() { }

        // --- Helpers for the scripts ------------------------------------------------------------------------------------
        protected T0 Own<T0>(T0 go) where T0 : UnityEngine.Object
        {
            if (go is GameObject g) made.Add(g);
            else if (go is Component cp) made.Add(cp.gameObject);
            else if (go is Material m) mats.Add(m);
            return go;
        }

        protected void Play(string id, float vol)
        {
            var clip = c.clip?.Invoke(id);
            if (clip == null) return;
            if (oneShots == null)
            {
                oneShots = new GameObject("Entrance sounds").AddComponent<AudioSource>();
                oneShots.playOnAwake = false;
                oneShots.spatialBlend = 0;
            }
            oneShots.PlayOneShot(clip, vol * c.volume);
        }

        protected AudioSource Loop(string id, float vol)
        {
            var clip = c.clip?.Invoke(id);
            if (clip == null) return null;
            var a = new GameObject("Entrance loop " + id).AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = true;
            a.spatialBlend = 0;
            a.volume = vol * c.volume;
            a.Play();
            loops.Add(a);
            return a;
        }

        // Each frame's beat: once, the frame t passes `at`.
        protected static bool Passed(float t, float dt, float at) => t >= at && t - dt < at;

        protected static float Ease(float u) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(u));

        // The fighter shown in one of their clips: once (held on its last frame) or looping, at `time` seconds into it.
        protected void Show(string clip, float time, bool once, float fade = 6)
        {
            var v = c.view;
            if (!v.CanShow(clip)) clip = null; // (no such clip: their idle, rather than nothing)
            v.showClip = clip;
            v.showClipTime = Mathf.Max(0, time);
            v.showOnce = once;
            v.showFade = fade;
        }

        // An actor model (a .glb from models/props: Gamabunta, Appa, the bench): its clips played by name, posed in world. Its
        // "glow_" materials are drawn as light (Mats.GlowParts), its "ice_" ones as see-through glass or ice (the Ice shader).
        protected class Actor
        {
            public GameObject go;
            public Transform holder;
            readonly GlbAsset asset;
            readonly Transform stage;
            readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();

            public Actor(EntranceScript s, string name, Transform parent)
            {
                stage = parent;
                asset = ModelLibrary.Get("assets/models/props/" + name + ".glb");
                holder = s.Own(new GameObject("Entrance " + name)).transform;
                holder.SetParent(parent, false);
                if (asset == null) return; // (missing: nothing drawn, the entrance still runs and the fighter still arrives)
                go = asset.Instantiate(holder);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (!nodes.ContainsKey(t.name)) nodes[t.name] = t;
                Mats.GlowParts(go);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials;
                    bool any = false;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (ms[i] == null || !ms[i].name.StartsWith("ice_")) continue;
                        var col = ms[i].HasProperty("_Color") ? ms[i].GetColor("_Color") : Color.white;
                        ms[i] = s.Own(Mats.Ice(new Color(col.r, col.g, col.b, Mathf.Min(col.a, 0.6f))));
                        any = true;
                    }
                    if (any) r.sharedMaterials = ms;
                }
            }

            // Held: on a bone (a hand slot: what's held is built in the fighter's own units, pointing along the slot's up), or
            // let go of (back in the stage where it is, for the entrance to move).
            public void Hold(Transform bone)
            {
                if (bone == null || holder.parent == bone) return;
                holder.SetParent(bone, false);
                holder.localPosition = Vector3.zero;
                holder.localRotation = Quaternion.identity;
                holder.localScale = Vector3.one;
            }
            public void LetGo()
            {
                if (holder.parent != stage) holder.SetParent(stage, true);
            }
            public bool Held => holder.parent != stage;

            public Transform Node(string n) => n != null && nodes.TryGetValue(n, out var t) ? t : null;
            public bool Has => go != null;

            public float ClipLength(string clip) => asset?.Clip(clip)?.duration ?? 0;

            // the clip at `time` seconds (looping: wrapped round)
            public void Play(string clip, float time, bool loop = false)
            {
                var cl = asset?.Clip(clip);
                if (cl == null) return;
                float len = Mathf.Max(0.0001f, cl.duration);
                cl.Apply(nodes, loop ? Mathf.Repeat(time, len) : Mathf.Clamp(time, 0, len));
            }

            // where it stands (its origin), which way it faces (25: right, 155: left, as the fighters), how tall it is
            public void Place(Vector3 at, float yaw, float height, float pitch = 0)
            {
                holder.localPosition = at;
                holder.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, pitch);
                holder.localScale = Vector3.one * height;
            }

            public void Show(bool on) { if (holder.gameObject.activeSelf != on) holder.gameObject.SetActive(on); }

            // its renderers' world bounds (for "has it left the screen")
            public Bounds WorldBounds()
            {
                var b = new Bounds(holder.position, Vector3.zero);
                bool any = false;
                if (go != null)
                    foreach (var r in go.GetComponentsInChildren<Renderer>())
                    {
                        if (!any) { b = r.bounds; any = true; }
                        else b.Encapsulate(r.bounds);
                    }
                return b;
            }
        }

        // Has this box left the camera's view altogether?
        protected bool OutOfView(Bounds b)
        {
            if (c.cam == null) return true;
            var planes = GeometryUtility.CalculateFrustumPlanes(c.cam);
            return !GeometryUtility.TestPlanesAABB(planes, b);
        }

        // The fighter's facing as a yaw (FighterView's: 25 right, 155 left).
        protected float Yaw => side > 0 ? 25 : 155;
        // ...and the way a fighter yaw (25 right, 90 the camera, 155 left) faces: a raw actor turned yaw + 90 faces it too.
        protected static Vector3 Facing(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.right;
        // The yaw (as the fighters') for facing right (+1) or left (-1).
        protected static float YawFor(int dir) => dir > 0 ? 25 : 155;

        // Where one of the fighter's bones is now (the stage's space; their spot + up `fallback` heights if there's no such bone).
        protected Vector3 BoneAt(string bone, float fallback = 0.5f)
        {
            var b = c.view.Bone(bone);
            return b != null ? c.stage.InverseTransformPoint(b.position) : new Vector3(x0, y0 + h * fallback, 0) + c.view.entranceOffset;
        }

        // The nearer end of the floor they stand on: its side (+1 right, -1 left) and where it is; no ledge either way (a
        // floor that runs off the screen): the way they face, and NaN.
        protected int NearLedge(out float edge)
        {
            bool l = !float.IsNaN(c.ledgeL), r = !float.IsNaN(c.ledgeR);
            if (l && (!r || x0 - c.ledgeL <= c.ledgeR - x0)) { edge = c.ledgeL; return -1; }
            if (r) { edge = c.ledgeR; return 1; }
            edge = float.NaN;
            return side;
        }

        // Something thrown or knocked loose (a can, a chair, a lid, a chicken): flying under gravity, spinning, coming to rest on
        // the floor (floorY: none under it once it's past a ledge, NaN: it keeps falling).
        protected class Tumbler
        {
            public Vector3 p, v, axis;
            public float spin, angle;
            public bool landed;
            public int bounces;
            public Tumbler(Vector3 p, Vector3 v, Vector3 axis, float spin) { this.p = p; this.v = v; this.axis = axis.normalized; this.spin = spin; }
            public Quaternion Rot => Quaternion.AngleAxis(angle, axis);
            // a step of dt seconds; true the moment it hits the floor
            public bool Step(float dt, float gravity, float floorY, float bounce = 0.3f, float rest = 0)
            {
                if (landed) return false;
                v += Vector3.down * gravity * dt;
                p += v * dt;
                angle += spin * dt;
                if (float.IsNaN(floorY) || p.y > floorY + rest || v.y > 0) return false;
                p.y = floorY + rest;
                bounces++;
                if (bounces > 2 || -v.y < 40) { landed = true; v = Vector3.zero; return true; }
                v = new Vector3(v.x * 0.5f, -v.y * bounce, v.z * 0.5f);
                spin *= 0.4f;
                return true;
            }
        }
    }
}
