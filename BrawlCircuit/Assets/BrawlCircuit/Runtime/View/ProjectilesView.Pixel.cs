// Terraria Guy's things in pixel art (ProjectilesView's part; his sheets: StreamingAssets/sprites/terraria, drawn by
// tools/sprites/terraria_guy.py): his shots and thrown things ("px:<item>": a sprite of his items sheet, turned along its
// flight when it's a dart or an arrow, spinning when it's thrown; "pxw:<thing>": his world sheet: the chest, the campfire
// with its flames), his blocks (dirt / wood / stone, cracking as they're worn), his workbench (from his Fighter).
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class ProjectilesView
    {
        const float PxUnit = 46f / 42f; // game units a pixel (his body: 42 px for his 46 units)
        static SpriteSet tgSet;
        readonly Dictionary<int, (GameObject go, Material mat, Material crack)> tgBenches = new Dictionary<int, (GameObject, Material, Material)>();

        static SpriteSet TgSet => tgSet ??= SpriteSet.Load("terraria");

        static GameObject PixelQuad(Transform parent, Texture2D tex, RectInt r, out Material m, float scale = PxUnit)
        {
            m = SpriteSet.Mat();
            SpriteSet.Frame(m, tex, r);
            var q = Mats.Primitive(PrimitiveType.Quad, parent, m);
            q.transform.localScale = new Vector3(r.width * scale, r.height * scale, 1);
            return q;
        }

        bool CreatePixel(Entry e, Projectile p, ProjectileDef pd)
        {
            if (e.visual == null || !(e.visual.StartsWith("px:") || e.visual.StartsWith("pxw:"))) return false;
            var s = TgSet;
            if (s == null) return true;
            string name = e.visual.Substring(e.visual.IndexOf(':') + 1);
            bool world = e.visual.StartsWith("pxw:");
            RectInt r;
            Texture2D tex;
            if (world && s.worldRects.TryGetValue(name, out r)) tex = s.world;
            else if (!world && s.itemRects.TryGetValue(name, out var ir)) { r = ir.rect; tex = s.items; }
            else return true;
            var q = PixelQuad(e.go.transform, tex, r, out var m);
            // something set down (his chest, his campfire): the sim's y is the floor it sits on, so its picture stands on it
            // (centred there, half of it was in the ground)
            float lift = world && pd != null && pd.sits ? r.height * PxUnit * 0.5f : 0;
            q.transform.localPosition = new Vector3(0, lift, 0);
            e.model = q.transform;
            e.core = m;
            if (name == "campfire") // its flames: a second quad over it, flickering through four frames
            {
                if (s.worldRects.TryGetValue("flame0", out var fr))
                {
                    var f = PixelQuad(e.go.transform, s.world, fr, out var fm);
                    f.transform.localPosition = new Vector3(0, lift + (r.height + fr.height * 0.4f) * PxUnit * 0.5f, -0.1f);
                    e.halo = fm;
                    e.spikes = f.transform;
                }
            }
            return true;
        }

        bool UpdatePixel(Entry e, Projectile p, ProjectileDef pd, float x, float y, Vector2 vel)
        {
            if (e.visual == null || !(e.visual.StartsWith("px:") || e.visual.StartsWith("pxw:"))) return false;
            e.go.transform.localPosition = new Vector3(x, y, -1);
            if (e.model == null) return true;
            string name = e.visual.Substring(e.visual.IndexOf(':') + 1);
            float face = p.facing < 0 ? -1 : 1;
            switch (name)
            {
                case "arrow": case "harpoon": case "bullet": case "goldsword": case "ember": case "spark":
                    // along its flight (drawn pointing right)
                    e.model.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - (name == "goldsword" ? 45 : 0));
                    e.model.localScale = new Vector3(Mathf.Abs(e.model.localScale.x), Mathf.Abs(e.model.localScale.y), 1);
                    break;
                case "paperplane":
                    e.model.localScale = new Vector3(Mathf.Abs(e.model.localScale.x) * face, Mathf.Abs(e.model.localScale.y), 1);
                    e.model.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(vel.y * 8, -25, 25) * face);
                    break;
                case "bananarang": case "yoyo": case "stickygrenade": case "bouncybomb": case "dynamite": case "grassblade":
                    e.model.localRotation = Quaternion.Euler(0, 0, -p.age * 24 * face); // spinning as it flies
                    if (p.target >= 0 || p.landed) e.model.localRotation = Quaternion.identity;
                    break;
                case "campfire":
                    if (e.spikes != null && e.halo != null && TgSet != null && TgSet.worldRects.TryGetValue("flame" + (p.age / 5 % 4), out var fr))
                        SpriteSet.Frame(e.halo, TgSet.world, fr);
                    if (e.spikes != null) e.spikes.gameObject.SetActive(p.landed);
                    break;
                default:
                    e.model.localScale = new Vector3(Mathf.Abs(e.model.localScale.x) * face, Mathf.Abs(e.model.localScale.y), 1);
                    break;
            }
            return true;
        }

        // his blocks: the material's sprite, a crack over it as it wears (blockHp: 12)
        GameObject MakePixelBlock(Block b)
        {
            var s = TgSet;
            var holder = new GameObject("Block " + b.kind);
            holder.transform.SetParent(root, false);
            float bw = (float)(b.x2 - b.x1), bh = (float)(b.y2 - b.y1);
            holder.transform.localPosition = new Vector3((float)(b.x1 + b.x2) / 2, (float)b.y1 + bh / 2, 0);
            if (s == null || !s.worldRects.TryGetValue(b.kind.Substring(2), out var r)) return holder;
            var q = PixelQuad(holder.transform, s.world, r, out _, bw / r.width);
            q.transform.localScale = new Vector3(bw, bh, 1);
            q.transform.localPosition = new Vector3(0, 0, 0.4f);
            if (s.worldRects.TryGetValue("crack1", out var cr))
            {
                var c = PixelQuad(holder.transform, s.world, cr, out var cm);
                c.transform.localScale = new Vector3(bw, bh, 1);
                c.transform.localPosition = new Vector3(0, 0, 0.3f);
                c.name = "crack";
                c.SetActive(false);
            }
            return holder;
        }

        void UpdatePixelBlock(Block b, GameObject go)
        {
            var c = go.transform.Find("crack");
            if (c == null || TgSet == null) return;
            int stage = b.hp >= 12 ? 0 : b.hp >= 8 ? 1 : b.hp >= 4 ? 2 : 3;
            c.gameObject.SetActive(stage > 0 || b.life < 60 && b.life % 10 < 5);
            if (stage > 0 && TgSet.worldRects.TryGetValue("crack" + stage, out var cr)) SpriteSet.Frame(c.GetComponent<Renderer>().sharedMaterial, TgSet.world, cr);
        }

        const float BenchBack = 10; // how far behind the fighters' plane his workbench stands

        // each Terraria Guy's workbench (standing while it has health)
        void UpdateBenches(SimWorld w)
        {
            var s = TgSet;
            foreach (var f in w.fighters)
            {
                bool up = GameData.Character(f.charId).terraria != null && f.tgBenchHp > 0 && f.IsActive;
                if (!tgBenches.TryGetValue(f.port, out var b))
                {
                    if (!up || s == null || !s.worldRects.TryGetValue("workbench", out var r)) continue;
                    var go = new GameObject("Workbench P" + (f.port + 1));
                    go.transform.SetParent(root, false);
                    var q = PixelQuad(go.transform, s.world, r, out var m);
                    q.transform.localPosition = new Vector3(0, r.height * PxUnit * 0.5f, 0.5f);
                    b = (go, m, null);
                    tgBenches[f.port] = b;
                }
                b.go.SetActive(up);
                // in the background, behind the fighters (he crafts standing in front of it: SimWorld.TgNearBench)
                if (up) b.go.transform.localPosition = new Vector3((float)f.tgBenchX, (float)f.tgBenchY, BenchBack);
            }
        }
    }
}
