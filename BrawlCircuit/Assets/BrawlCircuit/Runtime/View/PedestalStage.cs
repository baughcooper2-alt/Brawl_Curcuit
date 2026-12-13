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
            float x = slot * Spacing;
            s.fake = new Fighter(slot, def, new SpawnPoint { x = x, y = 0, facing = facing }, 1, false) { grounded = true };
            s.view = new FighterView(root.transform, s.fake, def, alt) { puppet = true };
            float h = Mathf.Max(0.5f, (float)def.height);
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
                    if (s.view == null) continue;
                    s.view.Update(s.fake, 1, time, dtFrames);
                    if (s.platform != null && ++s.settle == SettleFrames) Ground(s);
                }
            }
            catch (System.Exception e) { Broke(e); }
        }

        // The fighter's posed feet aren't at y 0 (the model is grounded on its bind pose's lowest point, and the idle
        // pose stands differently), so on a pedestal they hovered over its top. Once the idle has settled, the pedestal's top
        // is put at the lowest point of the posed mesh.
        const int SettleFrames = 12;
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
                if (s.platform != null) Object.Destroy(s.platform);
                if (s.cam != null) Object.Destroy(s.cam.gameObject);
                if (s.rt != null) { s.rt.Release(); Object.Destroy(s.rt); }
            }
            spots.Clear();
            Object.Destroy(root);
        }
    }
}
