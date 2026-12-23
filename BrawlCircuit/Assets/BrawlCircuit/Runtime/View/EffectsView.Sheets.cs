// =============================================================================
// EffectsView.Sheets.cs - the art pack's sprite-sheet effects (StreamingAssets/ui/kit/fx/*.png and their animation.json:
// a grid of frames, a frame rate), played as flat cards in the fight: hit sparks by how hard the hit was, a landing ring
// and dust, the KO blast, a psychic ring and a muzzle flash on shots. Over the game's own effects; a sheet that is
// missing just doesn't play.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        sealed class SheetDef
        {
            public Texture2D tex;
            public int cols = 4, rows = 4, frames = 16;
            public float fps = 30, scale = 1;
            public float aspect = 1; // a cell's height over its width (the KO column's are twice as tall as wide)
            public bool additive = true;
            public Vector2 pivot = new Vector2(0.5f, 0.5f); // the point placed at (x, y): 0..1 of the cell, from its top left
        }

        static readonly Dictionary<string, SheetDef> sheets = new Dictionary<string, SheetDef>();
        static Dictionary<string, object> sheetSpec;
        static Shader sheetShader;
        static Mesh sheetQuad;
        static readonly int FrameId = Shader.PropertyToID("_Frame"), ColorId = Shader.PropertyToID("_Color"), AdditiveId = Shader.PropertyToID("_Additive"),
            ZTestId = Shader.PropertyToID("_ZTest");

        // Whether sheet `name` is in the pack (the view swaps a model or shader effect for it only when it is).
        public static bool HasSheet(string name) => LoadSheet(name) != null;

        // A player's colour for the pack's white-and-grey sheets (respawn, KO, shield, ledge): their port's colour (a duo's
        // partner: its player's), lifted toward white by `white` so the hot cores stay bright.
        Color PlayerTint(int port, float white = 0.3f)
        {
            var f = FxFighter(port);
            int who = f != null ? f.player : port;
            return Color.Lerp(Mats.Hex(FighterView.PortColors[Mathf.Max(0, who) % 4]), Color.white, white);
        }

        // A pack sheet for another view to draw on cards of its own (Darwin's motes and palm glow: FighterView.Psychic.cs):
        // a material of its own (depth-tested like the world's sheets; null when the sheet or the shader is missing), its
        // grid and frame rate. Per card, set _Frame (columns, rows, frame) and _Color through a MaterialPropertyBlock.
        public static Material SheetMaterial(string name, out int cols, out int rows, out int frames, out float fps)
        {
            cols = rows = frames = 1; fps = 24;
            var d = LoadSheet(name);
            if (d == null) return null;
            if (sheetShader == null) sheetShader = Shader.Find("BrawlCircuit/FxSheet");
            if (sheetShader == null) return null;
            cols = d.cols; rows = d.rows; frames = d.frames; fps = d.fps;
            var mat = new Material(sheetShader) { mainTexture = d.tex };
            mat.SetFloat(AdditiveId, d.additive ? 1 : 0);
            mat.SetVector(FrameId, new Vector4(d.cols, d.rows, 0, 0));
            return mat;
        }

        public static Mesh SheetCardMesh() => SheetQuad();

        static Mesh SheetQuad()
        {
            if (sheetQuad == null)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sheetQuad = q.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(q);
            }
            return sheetQuad;
        }

        static Dictionary<string, object> fx60Spec;

        // A sheet by the name the game plays it by: the old pack's (ui/kit/fx), or while the new one's on, the art its alias
        // names (EffectsView.Fx60.cs: "fx60:<path>" from fx60/fx, "fx60t:<path>" the greyscale copy from fx60/tint).
        static SheetDef LoadSheet(string name)
        {
            name = Fx60Resolve(name);
            if (name == null) return null;
            if (sheets.TryGetValue(name, out var d)) return d;
            sheets[name] = null;
            string dir, file, key;
            Dictionary<string, object> spec;
            bool fx60 = name.StartsWith("fx60:") || name.StartsWith("fx60t:");
            if (fx60)
            {
                dir = Path.Combine(Application.streamingAssetsPath, "fx60");
                key = (name.StartsWith("fx60t:") ? "tint/" : "fx/") + name.Substring(name.IndexOf(':') + 1) + ".png";
                file = Path.Combine(dir, key);
                if (fx60Spec == null)
                {
                    string sp = Path.Combine(dir, "animation.json");
                    fx60Spec = (File.Exists(sp) ? Json.Parse(File.ReadAllText(sp)) as Dictionary<string, object> : null) ?? new Dictionary<string, object>();
                }
                spec = fx60Spec;
            }
            else
            {
                dir = Path.Combine(Application.streamingAssetsPath, "ui", "kit", "fx");
                file = Path.Combine(dir, name + ".png");
                key = "fx/" + name + ".png";
                if (sheetSpec == null)
                {
                    string specPath = Path.Combine(dir, "animation.json");
                    sheetSpec = File.Exists(specPath) ? Json.Parse(File.ReadAllText(specPath)) as Dictionary<string, object> : null;
                    sheetSpec = sheetSpec ?? new Dictionary<string, object>();
                }
                spec = sheetSpec;
            }
            if (!File.Exists(file)) return null;
            // (the new pack's cells are packed tight: no mipmaps, so neighbours don't bleed in)
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, !fx60) { name = "fx " + name, wrapMode = TextureWrapMode.Clamp };
            if (!tex.LoadImage(File.ReadAllBytes(file))) return null;
            d = new SheetDef { tex = tex };
            if (spec.TryGetValue(key, out var o))
            {
                d.cols = (int)Json.Num(o, "columns", 4);
                d.rows = (int)Json.Num(o, "rows", 4);
                d.frames = (int)Json.Num(o, "frames", d.cols * d.rows);
                d.fps = (float)Json.Num(o, "suggested_fps", 30);
                d.scale = (float)Json.Num(o, "scale", 1); // the sheet's art against the size callers ask for
                d.additive = !(o is Dictionary<string, object> od && od.TryGetValue("additive", out var ad) && ad is bool b && !b); // painted renders: alpha
                var cell = Json.Arr(o, "cell");
                if (cell != null && cell.Count == 2) d.aspect = System.Convert.ToSingle(cell[1]) / Mathf.Max(1, System.Convert.ToSingle(cell[0]));
                var pv = Json.Arr(o, "pivot");
                if (pv != null && pv.Count == 2) d.pivot = new Vector2(System.Convert.ToSingle(pv[0]), System.Convert.ToSingle(pv[1]));
            }
            sheets[name] = d;
            return d;
        }

        // Plays sheet `name` once at (x, y): `size` world units across, turned `rot` degrees, mirrored if flip,
        // `speed` x its frame rate, faded over its last frames.
        void Sheet(string name, float x, float y, float size, Color tint, bool additive = true, float rot = 0, bool flip = false, float speed = 1, float z = -3.6f)
            => SheetFx(name, x, y, size, tint, additive, rot, flip, speed, z, false);

        // The quad's centre for a sheet whose pivot goes at (x, y), `size` across, turned rot, mirrored if flip.
        static Vector2 PivotOffset(SheetDef d, float size, float rot, bool flip)
        {
            var o = new Vector2((0.5f - d.pivot.x) * size * (flip ? -1 : 1), (d.pivot.y - 0.5f) * size * d.aspect);
            return (Vector2)(Quaternion.Euler(0, 0, rot) * o);
        }

        // One sheet card: played once (faded over its last frames), or looped (no end: whoever made it ends it).
        Fx SheetFx(string name, float x, float y, float size, Color tint, bool additive, float rot, bool flip, float speed, float z, bool loop)
        {
            var d = LoadSheet(name);
            if (d == null || root == null) return null;
            if (sheetShader == null) sheetShader = Shader.Find("BrawlCircuit/FxSheet");
            if (sheetShader == null) return null;
            size *= d.scale;
            additive &= d.additive;
            var go = new GameObject("fx " + name);
            go.layer = root.gameObject.layer;
            go.transform.SetParent(root, false);
            var off = PivotOffset(d, size, rot, flip);
            go.transform.localPosition = new Vector3(x + off.x, y + off.y, z);
            go.transform.localRotation = Quaternion.Euler(0, 0, rot);
            go.transform.localScale = new Vector3(flip ? -size : size, size * d.aspect, 1);
            go.AddComponent<MeshFilter>().sharedMesh = SheetQuad();
            var mat = new Material(sheetShader) { mainTexture = d.tex };
            mat.SetFloat(AdditiveId, additive ? 1 : 0);
            mat.SetColor(ColorId, tint);
            mat.SetVector(FrameId, new Vector4(d.cols, d.rows, 0, 0));
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            float life = Mathf.Max(1, d.frames / Mathf.Max(1, d.fps * speed) * 60); // (sim frames: 60 a second)
            var fx = new Fx { go = go, mat = mat, life = loop ? float.MaxValue : life };
            if (loop)
                fx.update = (f, t) => f.mat.SetVector(FrameId, new Vector4(d.cols, d.rows, Mathf.Floor(f.age / 60f * d.fps * speed) % d.frames, 0));
            else fx.update = (f, t) =>
            {
                f.mat.SetVector(FrameId, new Vector4(d.cols, d.rows, Mathf.Min(d.frames - 1, Mathf.Floor(t * d.frames)), 0));
                var c = tint;
                c.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.75f, 1, t));
                f.mat.SetColor(ColorId, c);
            };
            live.Add(fx);
            return fx;
        }

        // A sheet on the KO layer (EffectsView.cs, PlaceKoLayer: 1 unit = half the screen's height), drawn over everything
        // like the KO's other pieces (`order` among them: 0 streaks, 1 flashes, 2 rings, 3 sparkles): its pivot at `at`,
        // `size` across, turned `rot`, played once and faded over its last quarter. The caller may swap its update (the
        // KO chips pick their own row and tumble).
        Fx KoSheet(string name, Vector2 at, float size, float rot, Color tint, int order, float speed = 1)
        {
            var d = LoadSheet(name);
            if (d == null || koLayer == null) return null;
            if (sheetShader == null) sheetShader = Shader.Find("BrawlCircuit/FxSheet");
            if (sheetShader == null) return null;
            size *= d.scale;
            var go = new GameObject("ko " + name);
            go.layer = koLayer.gameObject.layer;
            go.transform.SetParent(koLayer, false);
            var off = PivotOffset(d, size, rot, false);
            go.transform.localPosition = new Vector3(at.x + off.x, at.y + off.y, 0);
            go.transform.localRotation = Quaternion.Euler(0, 0, rot);
            go.transform.localScale = new Vector3(size, size * d.aspect, 1);
            go.AddComponent<MeshFilter>().sharedMesh = SheetQuad();
            var mat = new Material(sheetShader) { mainTexture = d.tex };
            mat.SetFloat(AdditiveId, d.additive ? 1 : 0);
            mat.SetFloat(ZTestId, (float)UnityEngine.Rendering.CompareFunction.Always);
            mat.renderQueue = 3100 + order;
            mat.SetColor(ColorId, tint);
            mat.SetVector(FrameId, new Vector4(d.cols, d.rows, 0, 0));
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            float life = Mathf.Max(1, d.frames / Mathf.Max(1, d.fps * speed) * 60);
            var fx = new Fx { go = go, mat = mat, life = life };
            fx.update = (f, t) =>
            {
                f.mat.SetVector(FrameId, new Vector4(d.cols, d.rows, Mathf.Min(d.frames - 1, Mathf.Floor(t * d.frames)), 0));
                var c = tint;
                c.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.75f, 1, t));
                f.mat.SetColor(ColorId, c);
            };
            live.Add(fx);
            return fx;
        }

        // A hit's spark from the polished pack: light / medium / heavy by its power (0..1), turned along the launch; a ring
        // round anything harder than a tap, a slash streak on a blade's hit, the starburst on a critical hit and a downward
        // cone on a meteor.
        void SheetHit(SimEvent e, Feel.AttackInfo info, Vector2 at)
        {
            if (ClawHit(e, info, at)) return; // Grudge's: three pink cuts instead (EffectsView.Grudge.cs)
            float power = (float)info.power;
            string name = power < 0.3f ? "hit-spark-light" : power < 0.65f ? "hit-spark-medium" : "hit-spark-heavy";
            float ang = (float)e.angle;
            bool left = e.dx < 0;
            float rot = left ? 180 - ang : ang;
            // (Darwin's, Koko's and Echo's in their own colour: the greyscale copy, tinted)
            var tint = Color.white;
            var by = FxFighter(e.attacker);
            if (Fx60On && !info.lethal && by != null && OwnColour(by.charId, out var main, out var light, out _))
            {
                name = "fx60t:shared/hit-" + name.Substring(10);
                tint = Color.Lerp(main, light, 0.45f);
            }
            Sheet(name, at.x, at.y, 14 + 22 * power, tint, true, rot, left, 1, -3.7f);
            if (power >= 0.3f && !info.multi) Sheet("hit-ring", at.x, at.y, 12 + 26 * power, Color.white, true, 0, false, 1.2f, -3.68f);
            if (info.fx?.spark == "slash") Sheet("hit-slash", at.x, at.y, 16 + 18 * power, Color.white, true, rot, left, 1.2f, -3.69f);
            bool own = tint != Color.white;
            if (info.meteor) Sheet(own ? "fx60t:shared/spike-hit" : "spike-burst", at.x, at.y, 18 + 16 * power, tint, true, 180, false, 1, -3.66f);
            if (info.crit) Sheet(own ? "fx60t:shared/critical-flash" : "crit-flash", at.x, at.y, (own ? 28 : 34) + 30 * power, tint, true, 0, false, 1, -3.65f);
        }
    }
}
