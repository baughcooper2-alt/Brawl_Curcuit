// A 2D pixel-art fighter (FighterView's part): Terraria Guy. His body is a flat quad always facing the camera (mirrored to
// face left), showing one frame of his sheet (StreamingAssets/sprites/<folder>/body_<armour>.png, its layout in
// frames.json: tools/sprites/terraria_guy.py); the frame comes from the same clip choice every fighter uses (Pick: his
// models.json profile's states / moves name his sprite clips, a move's impact share timed to its blow). The sheet is the one
// for the armour he's wearing (Fighter.tgArmor), and what he holds (profile "items": his sword / pickaxe / hatchet of his
// tier, a chest weapon, a bow...) is a second quad on his front hand, turned the way the frame's forearm points.
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // One sprite folder's sheets and layouts, loaded once.
    public class SpriteSet
    {
        public int fw, fh, cols, footX, footY;
        public Dictionary<string, (float fps, bool loop, int[] frames)> clips = new Dictionary<string, (float, bool, int[])>();
        public List<Vector3> hand = new List<Vector3>();      // per frame: the front hand (x, y px from the frame's top left) and its angle
        public Dictionary<string, Texture2D> sheets = new Dictionary<string, Texture2D>();
        public Texture2D items, world, fx, icons;
        public Dictionary<string, (RectInt rect, Vector2 grip, float deg)> itemRects = new Dictionary<string, (RectInt, Vector2, float)>();
        public Dictionary<string, RectInt> worldRects = new Dictionary<string, RectInt>(), fxRects = new Dictionary<string, RectInt>(), iconRects = new Dictionary<string, RectInt>();

        static readonly Dictionary<string, SpriteSet> cache = new Dictionary<string, SpriteSet>();

        public static Texture2D Tex(string path)
        {
            if (!File.Exists(path)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            return t.LoadImage(File.ReadAllBytes(path)) ? t : null;
        }

        static Dictionary<string, RectInt> Rects(string json)
        {
            var d = new Dictionary<string, RectInt>();
            if (!File.Exists(json)) return d;
            foreach (var kv in (Dictionary<string, object>)Json.Parse(File.ReadAllText(json)))
            {
                var r = Json.Arr(kv.Value, "rect");
                d[kv.Key] = new RectInt((int)(double)r[0], (int)(double)r[1], (int)(double)r[2], (int)(double)r[3]);
            }
            return d;
        }

        public static SpriteSet Load(string folder)
        {
            if (folder == null) return null;
            if (cache.TryGetValue(folder, out var s)) return s;
            string dir = Path.Combine(Application.streamingAssetsPath, "sprites", folder);
            string fj = Path.Combine(dir, "frames.json");
            if (!File.Exists(fj)) { cache[folder] = null; return null; }
            s = new SpriteSet();
            var j = Json.Parse(File.ReadAllText(fj));
            var size = Json.Arr(j, "size");
            s.fw = (int)(double)size[0]; s.fh = (int)(double)size[1];
            var foot = Json.Arr(j, "foot");
            s.footX = (int)(double)foot[0]; s.footY = (int)(double)foot[1];
            s.cols = Json.Int(j, "cols", 16);
            foreach (var kv in Json.Obj(j, "clips"))
            {
                var fr = Json.Arr(kv.Value, "frames");
                var a = new int[fr.Count];
                for (int i = 0; i < a.Length; i++) a[i] = (int)(double)fr[i];
                s.clips[kv.Key] = ((float)Json.Num(kv.Value, "fps", 10), Json.Bool(kv.Value, "loop"), a);
            }
            foreach (var h in Json.Arr(j, "hand"))
            {
                var a = (List<object>)h;
                s.hand.Add(new Vector3((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]));
            }
            foreach (var t in new[] { "none", "wood", "copper", "iron", "silver", "gold" })
            {
                var tex = Tex(Path.Combine(dir, "body_" + t + ".png"));
                if (tex != null) s.sheets[t] = tex;
            }
            s.items = Tex(Path.Combine(dir, "items.png"));
            s.world = Tex(Path.Combine(dir, "world.png"));
            s.fx = Tex(Path.Combine(dir, "fx.png"));
            s.icons = Tex(Path.Combine(dir, "icons.png"));
            string ij = Path.Combine(dir, "items.json");
            if (File.Exists(ij))
                foreach (var kv in (Dictionary<string, object>)Json.Parse(File.ReadAllText(ij)))
                {
                    var r = Json.Arr(kv.Value, "rect");
                    var g = Json.Arr(kv.Value, "grip");
                    s.itemRects[kv.Key] = (new RectInt((int)(double)r[0], (int)(double)r[1], (int)(double)r[2], (int)(double)r[3]),
                                           new Vector2((float)(double)g[0], (float)(double)g[1]), (float)Json.Num(kv.Value, "deg"));
                }
            s.worldRects = Rects(Path.Combine(dir, "world.json"));
            s.fxRects = Rects(Path.Combine(dir, "fx.json"));
            s.iconRects = Rects(Path.Combine(dir, "icons.json"));
            cache[folder] = s;
            return s;
        }

        // A rect of a texture as a material's scale / offset (y flipped: the sheets are top-down)
        public static void Frame(Material m, Texture2D tex, RectInt r)
        {
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(r.width / (float)tex.width, r.height / (float)tex.height);
            m.mainTextureOffset = new Vector2(r.x / (float)tex.width, 1 - (r.y + r.height) / (float)tex.height);
        }

        public static Material Mat()
        {
            var sh = Shader.Find("BrawlCircuit/PixelSprite") ?? Shader.Find("Sprites/Default");
            return new Material(sh);
        }
    }

    public partial class FighterView
    {
        public static readonly string[] Tiers = { "wood", "copper", "iron", "silver", "gold" };
        bool isSprite;
        SpriteSet spr;
        ModelProfile sprProfile;
        Transform sprHolder;
        GameObject sprQuad, sprItem;
        Material sprMat, sprItemMat;
        float sprUnit; // game units a pixel

        bool BuildSprite(ModelProfile profile, CharacterDef def)
        {
            spr = SpriteSet.Load(profile.sprite);
            if (spr == null || spr.sheets.Count == 0) return false;
            isSprite = true;
            sprProfile = profile;
            sprUnit = (float)def.height / Mathf.Max(1, profile.spritePx);
            // his own clip names for the states / moves (Pick reads them off the rig, as for a model)
            var own = new RigInfo();
            foreach (var kv in ModelLibrary.Rigs["sasquatch"].states) own.states[kv.Key] = kv.Value;
            foreach (var kv in profile.states) own.states[kv.Key] = kv.Value;
            foreach (var kv in profile.moves) own.moves[kv.Key] = kv.Value;
            rig = own;
            sprHolder = new GameObject("Sprite").transform;
            sprHolder.SetParent(pivot, false);
            sprMat = SpriteSet.Mat();
            mats.Add(sprMat); // (hit flashes, like any body's)
            sprQuad = Mats.Primitive(PrimitiveType.Quad, sprHolder, sprMat);
            sprQuad.name = "body";
            sprQuad.transform.localScale = new Vector3(spr.fw * sprUnit, spr.fh * sprUnit, 1);
            // the quad's centre: the feet (footX, footY of the frame) at his feet (the pivot is half his height up)
            sprQuad.transform.localPosition = new Vector3((spr.fw / 2f - spr.footX) * sprUnit, (spr.footY - spr.fh / 2f) * sprUnit - (float)def.height * 0.5f, 0);
            if (spr.items != null)
            {
                sprItemMat = SpriteSet.Mat();
                mats.Add(sprItemMat);
                sprItem = Mats.Primitive(PrimitiveType.Quad, sprHolder, sprItemMat);
                sprItem.name = "held";
                sprItem.SetActive(false);
            }
            return true;
        }

        float SpriteClipTime(string clip)
        {
            return spr != null && clip != null && spr.clips.TryGetValue(clip, out var c) ? c.frames.Length / Mathf.Max(1, c.fps) : 1;
        }

        // The frame for this tick, the right armour's sheet, mirrored to his facing, the held item on his hand.
        void AnimateSprite(Fighter f, float time)
        {
            var sel = Pick(f, time);
            string clip = sel.clip != null && spr.clips.ContainsKey(sel.clip) ? sel.clip : null;
            // a shared clip's name (the results screen's Brawl_Applause, a winner's Cheer): his own of that name, lower case
            if (clip == null && sel.clip != null)
            {
                string bare = sel.clip.StartsWith("Brawl_") ? sel.clip.Substring(6) : sel.clip;
                bare = bare.ToLowerInvariant();
                clip = spr.clips.ContainsKey(bare) ? bare : "idle";
            }
            clip ??= "idle";
            var c = spr.clips[clip];
            int n = c.frames.Length, k;
            if (rig.hold.TryGetValue(sel.key, out float h)) k = Mathf.Min(n - 1, (int)(h * n));
            else if (sel.cycles) k = (int)(Mathf.Repeat(sel.value, 1) * n) % n;
            else if (sel.loop) k = (int)(sel.value * c.fps) % n;
            else k = Mathf.Clamp((int)(Mathf.Clamp01(sel.value) * n), 0, n - 1);
            if (k < 0) k += n;
            int fi = c.frames[k];
            string tier = f.tgArmor >= 0 && f.tgArmor < Tiers.Length ? Tiers[f.tgArmor] : "none";
            if (!spr.sheets.TryGetValue(tier, out var sheet)) sheet = spr.sheets.TryGetValue("none", out var s0) ? s0 : null;
            if (sheet == null) return;
            SpriteSet.Frame(sprMat, sheet, new RectInt((fi % spr.cols) * spr.fw, (fi / spr.cols) * spr.fh, spr.fw, spr.fh));
            // always square on to the camera; facing left, mirrored
            sprHolder.rotation = Quaternion.identity;
            sprHolder.localScale = new Vector3(lastFacing >= 0 ? 1 : -1, 1, 1);
            // what's in his hand
            if (sprItem == null) return;
            string item = HeldItem(f, sel.key);
            if (item == null || !spr.itemRects.TryGetValue(item, out var ir) || fi >= spr.hand.Count) { sprItem.SetActive(false); return; }
            sprItem.SetActive(true);
            SpriteSet.Frame(sprItemMat, spr.items, ir.rect);
            var hand = spr.hand[fi];
            float u = sprUnit;
            // the hand in the holder's space: the frame's pixel (x down from its top) from the quad's corner
            var q = sprQuad.transform.localPosition;
            var hp = new Vector3(q.x + (hand.x - spr.fw / 2f) * u, q.y + (spr.fh / 2f - hand.y) * u, -0.2f);
            float deg = hand.z - ir.deg; // the item's own drawn direction turned onto the forearm's
            var t = sprItem.transform;
            t.localScale = new Vector3(ir.rect.width * u, ir.rect.height * u, 1);
            t.localRotation = Quaternion.Euler(0, 0, deg);
            // the grip on the hand: the quad's centre is (w/2, h/2) from its corner, the grip (gx, gy) from its top left
            var gripOff = new Vector3((ir.grip.x - ir.rect.width / 2f) * u, (ir.rect.height / 2f - ir.grip.y) * u, 0);
            t.localPosition = hp - t.localRotation * gripOff;
        }

        // The item a state / move anim holds: the profile's "items" entry, its tier filled in ({sword} {pickaxe} {hatchet}:
        // the one he has, wooden when it's broken; {chest}: his chest weapon, else the sword).
        string HeldItem(Fighter f, string selKey)
        {
            string key = selKey != null && selKey.StartsWith("move:") ? selKey.Substring(5) : selKey;
            string anim = f.move != null && def.Move(f.move) is MoveDef m ? m.anim : null;
            string spec = null;
            if (anim != null && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.GRAB
                                 || f.state == FState.THROW || f.state == FState.GRAB_HOLD) && sprProfile.items.TryGetValue(anim, out var a)) spec = a;
            else if (key != null && sprProfile.items.TryGetValue(key, out var b)) spec = b;
            if (spec == null) return null;
            string T(int tier) => Tiers[Mathf.Clamp(tier, 0, Tiers.Length - 1)];
            return spec.Replace("{sword}", "sword_" + T(f.tgSwordBroken ? 0 : f.tgSword)).Replace("{pickaxe}", "pickaxe_" + T(f.tgPickBroken ? 0 : f.tgPick))
                       .Replace("{hatchet}", "hatchet_" + T(f.tgHatchetBroken ? 0 : f.tgHatchet)).Replace("{chest}", f.tgChest ?? "sword_" + T(f.tgSword));
        }
    }
}
