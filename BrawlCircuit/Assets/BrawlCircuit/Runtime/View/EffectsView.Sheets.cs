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
            public Texture2D tex; // (null while it's still being unpacked: SheetLoader.cs)
            public SheetLoader.Job job;
            public readonly List<Material> waiting = new List<Material>(); // ...what's showing it meanwhile (nothing), given it once it's here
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
            var mat = SheetMat(d);
            mat.SetFloat(AdditiveId, d.additive ? 1 : 0);
            mat.SetVector(FrameId, new Vector4(d.cols, d.rows, 0, 0));
            return mat;
        }

        public static Mesh SheetCardMesh() => SheetQuad();

        static Texture2D noSheet;
        static Texture2D NoSheet()
        {
            if (noSheet == null)
            {
                noSheet = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "no sheet" };
                noSheet.SetPixel(0, 0, Color.clear);
                noSheet.Apply(false, true);
            }
            return noSheet;
        }

        // A material showing sheet `d`: see-through until the sheet is unpacked, if it's still on its way.
        static Material SheetMat(SheetDef d)
        {
            if (d.tex != null) return new Material(sheetShader) { mainTexture = d.tex };
            var mat = new Material(sheetShader) { mainTexture = NoSheet() };
            if (d.job != null)
            {
                d.waiting.Add(mat);
                SheetLoader.Hurry(d.job);
            }
            return mat;
        }

        static bool preloading;

        // The sheets any fight plays, and each fighter's own: what a match can be expected to show. (One left out still
        // plays: it's only a few frames late the first time.)
        static readonly string[] MatchSheets =
        {
            "hit-spark-light", "hit-spark-medium", "hit-spark-heavy", "crit-flash", "shield-bubble", "shield-hit", "dust-puff-small", "dust-puff-big",
            "skid-dust", "pivot-scuff", "air-jump-ring", "jump-ring", "launch-burst", "grab-flash", "grab-release", "parry-flash", "charge-swirl", "tech-flash", "wall-hit",
            "ledge-glint", "shield-break-shards", "dizzy-stars", "respawn-pad", "respawn-beam", "final-ready-aura", "spike-burst", "fx60:shared/trip-hit",
            "fx60t:shared/ko-edge-column", "hit-slash", "dodge-shimmer", "armor-up", "ko-chips", "respawn-leave", "clank-spark",
        };
        static readonly Dictionary<string, string[]> FighterSheets = new Dictionary<string, string[]>
        {
            { "darwin", new[] { "fx60t:shared/hit-light", "fx60t:shared/hit-medium", "fx60t:shared/hit-heavy", "fx60t:shared/spike-hit", "fx60t:shared/critical-flash",
                "psy-motes", "psy-hover", "psy-palm-glow", "psy-djump", "counter-flash", "fx60:darwin/rock-throw-dust", "fx60:darwin/rock-trail", "fx60:darwin/rock-impact",
                "fx60:darwin/gravity-gauntlet-field-loop", "fx60:darwin/gravity-rival-float-loop", "fx60:darwin/charged-punch-glow-loop", "fx60:darwin/banana-gun-flash",
                "fx60:darwin/banana-laser-loop", "fx60:darwin/banana-laser-impact", "fx60:darwin/disc-spin-trail", "fx60:darwin/disc-shock", "fx60:darwin/disc-trap-pulse-loop",
                "fx60:darwin/eureka-one", "fx60:darwin/eureka-two", "fx60:darwin/eureka-three", "fx60:darwin/eureka-spend", "fx60:darwin/portal-swirl-loop", "fx60:darwin/portal-caught" } },
            { "duddud", new[] { "fx60t:shared/hit-light", "fx60t:shared/hit-medium", "fx60t:shared/hit-heavy", "fx60t:shared/spike-hit", "fx60t:shared/critical-flash",
                "fx60:koko/blaster-bolt", "fx60:koko/overcharged-bolt", "fx60:koko/muzzle-right", "fx60:koko/twin-plasma-beam-loop", "shell-casing" } },
            { "echo", new[] { "fx60t:shared/hit-light", "fx60t:shared/hit-medium", "fx60t:shared/hit-heavy", "fx60t:shared/spike-hit", "fx60t:shared/critical-flash" } },
        };

        // The sheets these fighters' match will want, unpacked behind the entrances and the countdown.
        public static void PreloadSheets(List<string> fighters)
        {
            preloading = true;
            void Want(string name)
            {
                if (LoadSheet(name) == null) return;
                string real = Fx60Resolve(name);
                if (!real.EndsWith("-loop")) return;
                string stem = real.Substring(0, real.Length - 5);
                LoadSheet(stem + "-start");
                LoadSheet(stem + "-end");
            }
            try
            {
                foreach (var n in MatchSheets) Want(n);
                foreach (var f in fighters) if (FighterSheets.TryGetValue(f, out var own)) foreach (var n in own) Want(n);
            }
            finally { preloading = false; }
        }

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
            d = new SheetDef();
            var def = d;
            // (the new pack's cells are packed tight: no mipmaps, so neighbours don't bleed in)
            d.job = new SheetLoader.Job { file = file, name = "fx " + name, mips = !fx60 };
            d.job.done = tex =>
            {
                def.tex = tex;
                def.job = null;
                foreach (var m in def.waiting) if (m != null) m.mainTexture = tex != null ? tex : NoSheet();
                def.waiting.Clear();
            };
            // (an offline capture films frame by frame: its effects are there from their first)
            if (!Application.isPlaying || Time.captureDeltaTime > 0) SheetLoader.Now(d.job);
            else SheetLoader.Ask(d.job, !preloading);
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
            var mat = SheetMat(d);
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
            var mat = SheetMat(d);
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
            if (ScourgeHit(e, info, at)) return; // Scourge's: deep yellow (EffectsView.Scourge.cs)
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
