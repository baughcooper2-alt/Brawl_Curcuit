// The pictures in CUSTOMIZE > KO: a KO effect played as a match plays it (EffectsView.ShowKo), off to one side of everything
// for a camera of its own, and a still of each one's burst for its tile. Nothing is drawn while nothing plays.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlCircuit.View
{
    public sealed class KoShow
    {
        const float Half = 100, Fov = 38;          // half the picture's height in game units; the match camera's lens
        const float StillAge = 25;                 // the frame of the burst a still shows: all of it out, none of it gone
        const int StillW = 480, StillH = 308;

        // Where the effect comes in from on the live picture, across from its left edge (0..1): behind the roster.
        const float From = 0.15f;

        readonly GameObject root, stillAt;
        readonly Camera cam;
        readonly EffectsView fx;
        readonly RenderTexture live;
        readonly Dictionary<KoStyle, RenderTexture> stills = new Dictionary<KoStyle, RenderTexture>();
        readonly List<KoStyle> wanted = new List<KoStyle>();

        // The effect playing over the whole screen (null: none is).
        public Texture Live => fx.Showing ? live : null;

        public KoShow(Transform parent)
        {
            root = new GameObject("KO show");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(40000, 0, 0); // (the menus' arena is as far the other way)
            fx = new EffectsView(root.transform) { viewRect = () => new Rect(-Half * 16 / 9, -Half, Half * 32 / 9, Half * 2) };
            stillAt = new GameObject("Still");
            stillAt.transform.SetParent(root.transform, false);
            stillAt.transform.localPosition = new Vector3(0, 4000, 0);
            stillAt.SetActive(false);
            int h = Mathf.Clamp(UnityEngine.Screen.height, 720, 1080);
            live = new RenderTexture(h * 16 / 9, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "KO show" };
            var go = new GameObject("KO camera");
            go.transform.SetParent(root.transform, false);
            cam = go.AddComponent<Camera>();
            cam.enabled = false; // (drawn by hand, only while something plays)
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 1;
            cam.farClipPlane = 3000;
            cam.allowHDR = false;
        }

        // An effect's still (null until it has been drawn: one a frame).
        public Texture Still(KoStyle style)
        {
            if (stills.TryGetValue(style, out var t) && t != null && t.IsCreated()) return t;
            if (!wanted.Contains(style)) wanted.Add(style);
            return null;
        }

        public void Play(KoStyle style)
        {
            fx.TickShown(1e4f); // (whatever was playing is over)
            fx.ShowKo(style, new Vector2(2 * From * 16 / 9 - 16f / 9, 0), Mats.Hex(FighterView.PortColors[1]));
        }

        // Every frame while the page is up.
        public void Update(float dt)
        {
            if (wanted.Count > 0) { DrawStill(wanted[0]); wanted.RemoveAt(0); }
            if (!fx.Showing) return;
            fx.TickShown(Mathf.Min(dt * 60, 4));
            Shoot(live, new Color(0, 0, 0, 0), Vector3.zero, Half);
        }

        void Shoot(RenderTexture to, Color back, Vector3 at, float half)
        {
            cam.transform.localPosition = at - Vector3.forward * (half / Mathf.Tan(Fov / 2 * Mathf.Deg2Rad));
            cam.backgroundColor = back;
            cam.targetTexture = to;
            cam.aspect = to.width / (float)to.height;
            cam.Render();
            cam.targetTexture = null;
        }

        void DrawStill(KoStyle style)
        {
            var shader = Shader.Find("BrawlCircuit/KoSolid");
            if (shader == null) return;
            if (stills.TryGetValue(style, out var old) && old != null) { old.Release(); Object.Destroy(old); }
            var to = stills[style] = new RenderTexture(StillW, StillH, 0, RenderTextureFormat.ARGB32) { useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, name = "KO " + style.name }; // (drawn smaller than it is)
            var turn = Quaternion.Euler(0, -14, 0);
            var burst = new KoBurst3D(style.burst, 7, Quaternion.Inverse(turn) * Vector3.down);
            burst.Build(StillAge);
            // framed on what there is of it, the odd spark flown far off left out
            var xs = new List<float>(); var ys = new List<float>();
            foreach (var v in burst.verts) { var p = turn * v; xs.Add(p.x); ys.Add(p.y); }
            xs.Sort(); ys.Sort();
            int cut = xs.Count / 40;
            float x0 = xs[cut], x1 = xs[xs.Count - 1 - cut], y0 = ys[cut], y1 = ys[ys.Count - 1 - cut];
            float half = 1.12f * Mathf.Max((y1 - y0) / 2, (x1 - x0) / 2 * StillH / StillW);
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(burst.verts); mesh.SetNormals(burst.normals); mesh.SetUVs(0, burst.hull); mesh.SetColors(burst.colors); mesh.SetTriangles(burst.tris, 0);
            var mat = new Material(shader);
            var go = new GameObject("KO still");
            go.transform.SetParent(stillAt.transform, false);
            go.transform.localRotation = turn;
            go.transform.localScale = Vector3.one * Half;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            stillAt.SetActive(true);
            var shot = RenderTexture.GetTemporary(StillW, StillH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); // (a smoothed one keeps no smaller copies)
            Shoot(shot, Color.Lerp(new Color(0.03f, 0.06f, 0.14f), style.glow, 0.16f), stillAt.transform.localPosition + new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0) * Half, half * Half);
            Graphics.Blit(shot, to);
            to.GenerateMips();
            RenderTexture.ReleaseTemporary(shot);
            stillAt.SetActive(false);
            Object.Destroy(go); Object.Destroy(mesh); Object.Destroy(mat);
        }

        public void Destroy()
        {
            fx.TickShown(1e4f);
            foreach (var t in stills.Values) if (t != null) { t.Release(); Object.Destroy(t); }
            live.Release();
            Object.Destroy(live);
            Object.Destroy(root);
        }
    }
}
