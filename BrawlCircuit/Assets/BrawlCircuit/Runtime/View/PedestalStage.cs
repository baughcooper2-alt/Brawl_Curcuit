// =============================================================================
// PedestalStage.cs - the menus' 3D fighters: each pedestal on the character select (and the CUSTOMIZE preview) shows a
// fighter's own model standing in their idle, filmed by a camera of its own into a texture the menu draws on the
// pedestal. Like the results screen's puppets (ResultsStage): a FighterView of a stand-in Fighter, far away from any
// stage so nothing else is in shot. Menus run on unscaled time, so the idle plays even with the sim stopped.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class PedestalStage
    {
        const float Fov = 30, Spacing = 60;
        const int TexW = 960, TexH = 1280; // (sharp on a 4K screen: thin gaps between fur clumps don't flicker)

        class Spot
        {
            public string id;
            public int facing, alt;     // alt: the colour it's shown in (FighterView altIndex)
            public Fighter fake;
            public FighterView view;
            public Camera cam;
            public RenderTexture rt;
            public GameObject platform; // the owner's 3D pedestal under the fighter (null if its model is missing)
            public float size, height, x;          // the pedestal's scale (fighter height * PlatformSpan)
            public int settle;          // frames shown so far; at SettleFrames the pedestal is moved up to the feet
            public CharacterDef def;
            public string play;         // a move playing once (an emote, a ready pose: Play), then back to the idle
            public float playT, yaw;    // when it started; the turn the menu gives the fighter (CUSTOMIZE's rotation)
            public int shown = -100;    // the frame the menu last showed this pedestal (unshown: its camera stops)
            public Transform anchor;    // in the menu world: the spot the fighter stands on (MenuWorld)
            public float ground, enterAt; // ...the lift that puts their posed feet on the deck; when they appeared
        }

        // The menus' 3D arena (null: the old way, each pedestal filmed into a texture of its own). With it, each fighter
        // stands on a spot in the arena (SetSpot) and the arena's own camera films them.
        public readonly MenuWorld world;
        public bool calm; // reduced motion: no entrance moves

        public PedestalStage(Transform parent, MenuWorld world) : this(parent) { this.world = world; }

        // In the menu world: puts pedestal `slot`'s fighter on `spot`, facing right (1) or left (-1).
        public void SetSpot(int slot, MenuWorld.Spot spot)
        {
            if (world == null || !spots.TryGetValue(slot, out var s)) return;
            var t = world.SpotTransform(spot);
            if (s.anchor == null)
            {
                s.anchor = new GameObject("Menu fighter " + slot).transform;
                s.anchor.SetParent(world.root.transform, false);
            }
            if (s.view != null && s.view.root.transform.parent != s.anchor) s.view.root.transform.SetParent(s.anchor, false);
            s.anchor.localPosition = t.localPosition;
        }

        // The owner's 3D pedestals (models/props: about 1 unit across, Y up, centred on the origin): P1 red, P2 blue.
        static readonly Dictionary<string, GlbAsset> platformAssets = new Dictionary<string, GlbAsset>();
        const float PlatformHalfH = 0.059f; // the models' half thickness (their own units): their top at this height

        // How wide the pedestal is against the fighter standing on it (fighter heights).
        const float PlatformSpan = 1.25f;

        static GameObject MakePlatform(Transform parent, int slot)
        {
            string file = slot == 1 ? "platform-p2-blue.glb" : "platform-p1-red.glb";
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "models", "props", file);
            if (!System.IO.File.Exists(path)) return null;
            if (!platformAssets.TryGetValue(path, out var asset))
            {
                platformAssets[path] = asset = GlbLoader.Load(path, (tex, col) => Mats.Model(col, tex));
                foreach (var r in asset.template.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null) { BrawlCircuit.Render.Looks.Apply(m, "painted"); m.SetFloat("_Outline", 0); }
            }
            var go = asset.Instantiate(parent);
            go.name = "Pedestal " + slot;
            return go;
        }

        // Whether pedestal `slot` stands its fighter on the 3D pedestal (the menu then draws no pedestal picture).
        public bool HasPlatform(int slot) => spots.TryGetValue(slot, out var s) && s.view != null && s.platform != null;

        readonly GameObject root;
        readonly Dictionary<int, Spot> spots = new Dictionary<int, Spot>();

        public PedestalStage(Transform parent)
        {
            root = new GameObject("Menu pedestals");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0, -30000, 0); // far from the stage and the results' puppets
        }

        // The texture a pedestal shows (null until something stands on it).
        public Texture Tex(int slot) => spots.TryGetValue(slot, out var s) && s.view != null ? s.rt : null;

        // Puts `id` on pedestal `slot` facing right (1) or left (-1); null clears it. Same fighter: nothing changes.
        public void Show(int slot, string id, int facing, int alt = 0)
        {
            if (broken) return;
            if (spots.TryGetValue(slot, out var seen)) seen.shown = Time.frameCount;
            try { Place(slot, id, facing, alt); }
            catch (System.Exception e) { Broke(e); }
        }

        // A fighter that can't be built or animated here mustn't stop the menu: log it once, leave the pedestals empty.
        bool broken;
        void Broke(System.Exception e)
        {
            broken = true;
            Debug.LogWarning("[BrawlCircuit] Menu pedestals turned off: " + e);
            foreach (var s in spots.Values) { s.view?.Destroy(); s.view = null; }
        }

        void Place(int slot, string id, int facing, int alt)
        {
            if (id != null && GameData.Characters.TryGetValue(id, out var who)) facing = ModelLibrary.ShowFacing(who, facing);
            if (!spots.TryGetValue(slot, out var s)) spots[slot] = s = new Spot();
            if (s.id == id && s.facing == facing && s.alt == alt && (id == null || s.view != null)) return;
            s.view?.Destroy();
            s.view = null;
            s.fake = null;
            s.id = id;
            s.facing = facing;
            s.alt = alt;
            if (id == null || !GameData.Characters.ContainsKey(id)) return;
            var def = GameData.Character(id);
            float x = world != null ? 0 : slot * Spacing;
            s.fake = new Fighter(slot, def, new SpawnPoint { x = x, y = 0, facing = facing }, 1, false) { grounded = true };
            if (world != null && s.anchor == null)
            {
                s.anchor = new GameObject("Menu fighter " + slot).transform;
                s.anchor.SetParent(world.root.transform, false);
            }
            s.view = new FighterView(world != null ? s.anchor : root.transform, s.fake, def, alt) { puppet = true };
            s.def = def;
            s.ground = 0;
            s.enterAt = Time.unscaledTime;
            s.play = null;
            s.shown = Time.frameCount;
            float h = Mathf.Max(0.5f, (float)def.height);
            s.height = Mathf.Max(0.5f, (float)def.height);
            s.x = x;
            s.settle = 0;
            if (world != null)
            {
                // (the arena has the podiums and the camera) their environment's rim light, and their entrance move
                s.view.SetRim(MenuEnvironments.For(id).rim);
                if (!calm) Play(slot, MenuEnvironments.Fighter(id).entrance);
                return;
            }
            // the fighter in the middle of the pedestal's top, the pedestal sized to them
            if (s.platform == null) s.platform = MakePlatform(root.transform, slot);
            float d = h * PlatformSpan;
            if (s.platform != null)
            {
                s.platform.transform.localScale = Vector3.one * d;
                s.size = d;
                s.settle = 0;
                s.platform.transform.localPosition = new Vector3(x, -PlatformHalfH * d, 0);
            }
            s.height = h;
            s.x = x;
            Frame(s, 0);
        }

        // The shot: the fighter's head to the pedestal's whole base (its front rim, seen from a little above, sits below
        // its bottom face), with a margin. `platTop`: where the pedestal's top is (moved up to the feet by Ground).
        void Frame(Spot s, float platTop)
        {
            float top = s.height * 1.05f, bottom = 0;
            if (s.platform != null) bottom = platTop - 2 * PlatformHalfH * s.size - 0.3f * s.size;
            Aim(s, new Vector3(s.x, (top + bottom) * 0.5f, 0), (top - bottom) * 1.1f, s.facing);
        }

        // How far round the pedestal camera swings toward the fighter's front (degrees): the match camera films them side
        // on, which on a pedestal showed Koko's backpack and the pistol across his face; a three-quarter view shows the face.
        const float Turn = 35;

        // The pedestal's camera: filming `centre` (in the root's space) `span` tall, from where the match camera looks,
        // swung round toward the front of a fighter facing `facing`.
        void Aim(Spot s, Vector3 centre, float span, int facing)
        {
            if (s.cam == null)
            {
                var go = new GameObject("Pedestal camera");
                go.transform.SetParent(root.transform, false);
                s.cam = go.AddComponent<Camera>();
                s.cam.allowHDR = false; // (its see-through background: the HDR format, R11G11B10, holds no alpha)
                s.cam.clearFlags = CameraClearFlags.SolidColor;
                s.cam.backgroundColor = new Color(0, 0, 0, 0);
                s.cam.fieldOfView = Fov;
                s.rt = new RenderTexture(TexW, TexH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Pedestal" };
                s.cam.targetTexture = s.rt;
            }
            var main = Camera.main;
            var rot = main != null && main != s.cam ? main.transform.rotation : Quaternion.identity;
            rot = Quaternion.AngleAxis(-facing * Turn, Vector3.up) * rot;
            float d = span * 0.5f / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            var world = root.transform.TransformPoint(centre);
            s.cam.transform.rotation = rot;
            s.cam.transform.position = world - (rot * Vector3.forward) * d;
            s.cam.nearClipPlane = Mathf.Max(0.05f, d * 0.3f);
            s.cam.farClipPlane = d * 2.5f;
        }

        // Once a frame (unscaled time): every fighter's idle moves on.
        public void Update(float time, float dt)
        {
            if (broken) return;
            float dtFrames = Mathf.Min(4, dt * 60);
            try
            {
                foreach (var s in spots.Values)
                {
                    // a pedestal the menu stopped drawing: its camera off (nothing renders for a screen that's gone)
                    bool live = s.shown >= Time.frameCount - 3;
                    if (s.cam != null) s.cam.enabled = live;
                    if (world != null && s.view != null && !live) s.view.root.SetActive(false); // (in the arena: off stage)
                    if (s.view == null || !live) continue;
                    var m = s.play != null && s.def != null ? s.def.Move(s.play) : null;
                    float fr = (time - s.playT) * 60;
                    if (m != null && fr < m.total)
                    {
                        if (s.fake.state != FState.ATTACK || s.fake.move != s.play) s.fake.EnterState(FState.ATTACK, s.play);
                        s.fake.stateFrame = 1 + (int)fr;
                        s.view.Update(s.fake, fr - (int)fr, time, dtFrames);
                    }
                    else
                    {
                        s.play = null;
                        if (s.fake.state != FState.IDLE) s.fake.EnterState(FState.IDLE);
                        s.view.Update(s.fake, 1, time, dtFrames);
                    }
                    var tr = s.view.root.transform;
                    // in the arena the fighter turns toward the camera itself (on a pedestal its camera swings round)
                    float turn = s.yaw + (world != null ? s.facing * (Turn + ModelLibrary.ShowMore(s.def)) : 0);
                    if (turn != 0) tr.localRotation = Quaternion.AngleAxis(turn, Vector3.up) * tr.localRotation;
                    if (world != null)
                    {
                        // stepping in: a quick rise and grow onto the deck
                        float e = Mathf.Clamp01((time - s.enterAt) / 0.3f);
                        e = 1 - (1 - e) * (1 - e) * (1 - e);
                        tr.localPosition += Vector3.up * (s.ground - (1 - e) * 0.08f * s.height);
                        tr.localScale *= Mathf.Lerp(0.88f, 1, e);
                        if (++s.settle == WorldSettle) // (once the step-in is over and the idle has settled)
                        {
                            float low = LowestPoint(s.view.root, s.anchor);
                            if (low != float.MaxValue && Mathf.Abs(low) < s.height * 0.5f) s.ground = -(low - s.ground);
                        }
                        if (s.settle > WorldSettle && Hovers(s.id)) tr.localPosition += Vector3.up * (0.035f * s.height * (1 + Mathf.Sin(time * 1.7f)));
                        continue;
                    }
                    // a floating fighter (Darwin, by his telekinesis) bobs gently over the pedestal once it's grounded
                    if (s.settle > SettleFrames && Hovers(s.id)) tr.localPosition += Vector3.up * (0.035f * s.height * (1 + Mathf.Sin(time * 1.7f)));
                    if (s.platform != null && ++s.settle == SettleFrames) Ground(s);
                }
            }
            catch (System.Exception e) { Broke(e); }
        }

        // Plays `move` (one of the fighter's own: a taunt) once on pedestal `slot`, then back to the idle. A move the
        // fighter doesn't have: nothing (the idle goes on). True if it started.
        public bool Play(int slot, string move)
        {
            if (broken || move == null || !spots.TryGetValue(slot, out var s) || s.view == null || s.def?.Move(move) == null) return false;
            s.play = move;
            s.playT = Time.unscaledTime;
            return true;
        }

        // Whether pedestal `slot` is in the middle of a Play.
        public bool Playing(int slot) => spots.TryGetValue(slot, out var s) && s.play != null;

        // The turn round the fighter's own axis the menu wants (degrees; CUSTOMIZE's rotation).
        public void SetYaw(int slot, float deg) { if (spots.TryGetValue(slot, out var s)) s.yaw = deg; }

        static bool Hovers(string id) => id == "darwin";

        // The fighter's posed feet aren't at y 0 (the model is grounded on its bind pose's lowest point, and the idle
        // pose stands differently), so on a pedestal they hovered over its top. Once the idle has settled, the pedestal's top
        // is put at the lowest point of the posed mesh.
        const int SettleFrames = 12, WorldSettle = 60;
        static Mesh bakeMesh;

        void Ground(Spot s)
        {
            float low = LowestPoint(s.view.root, root.transform);
            if (low == float.MaxValue || Mathf.Abs(low) > s.size * 0.5f) return; // (nothing measured, or something odd: leave it)
            var p = s.platform.transform.localPosition;
            s.platform.transform.localPosition = new Vector3(p.x, low - PlatformHalfH * s.size, p.z);
            Frame(s, low);
        }

        // The lowest point of a posed fighter (its skinned meshes as posed now), as a height in `space`. float.MaxValue: none.
        public static float LowestPoint(GameObject fighter, Transform space)
        {
            float low = float.MaxValue;
            foreach (var r in fighter.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    if (bakeMesh == null) bakeMesh = new Mesh();
                    smr.BakeMesh(bakeMesh, true);
                    // (BakeMesh with useScale bakes the renderer's scale in: only its position and rotation are left)
                    var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    foreach (var v in bakeMesh.vertices) low = Mathf.Min(low, space.InverseTransformPoint(m.MultiplyPoint3x4(v)).y);
                }
                else if (r is MeshRenderer && r.GetComponent<MeshFilter>()?.sharedMesh is Mesh mesh)
                    foreach (var v in mesh.vertices) low = Mathf.Min(low, space.InverseTransformPoint(r.transform.TransformPoint(v)).y);
            }
            return low;
        }

        public void Destroy()
        {
            foreach (var s in spots.Values)
            {
                s.view?.Destroy();
                if (s.anchor != null) Object.Destroy(s.anchor.gameObject);
                if (s.platform != null) Object.Destroy(s.platform);
                if (s.cam != null) Object.Destroy(s.cam.gameObject);
                if (s.rt != null) { s.rt.Release(); Object.Destroy(s.rt); }
            }
            spots.Clear();
            Object.Destroy(root);
        }
    }
}
