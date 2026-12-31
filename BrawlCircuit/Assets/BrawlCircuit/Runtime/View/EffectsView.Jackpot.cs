// =============================================================================
// EffectsView.Jackpot.cs - Jackpot's cards, chips, coins and dice, drawn from the sim's events and state (Sim/Engine/Jackpot.cs):
//   * real little cards, chips and coins thrown about (models/props/jackpot_*.glb, made into one coloured mesh each and used again)
//   * the reels over his slot machine: they spin, stop one column at a time, and the line that pays lights up
//   * the joker that has hold of somebody, laughing behind them
//   * the wind out of his umbrella, the litter out of his rubbish bag, the blasts of his dice, his Powers and his Circuit Breaker
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly Color JkGold = new Color(1f, 0.78f, 0.20f), JkPale = new Color(1f, 0.96f, 0.78f), JkGreen = new Color(0.10f, 0.68f, 0.36f), JkRed = new Color(0.92f, 0.12f, 0.24f), JkPlum = new Color(0.46f, 0.14f, 0.62f);
        static readonly Color JkWind = new Color(0.90f, 0.98f, 1f);
        static readonly string[] JkSuits = { "spade", "heart", "club", "diamond" };
        static readonly Dictionary<string, Mesh> jkMeshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Sprite> jkIcons = new Dictionary<string, Sprite>();

        // One of his props as a single mesh, its colours in the vertices (a little darker where it faces down or away).
        static Mesh JkMesh(string name)
        {
            if (jkMeshes.TryGetValue(name, out var mesh) && mesh != null) return mesh;
            var asset = ModelLibrary.Get("assets/models/props/jackpot_" + name + ".glb");
            if (asset == null) return null;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var tri = new List<int>();
            foreach (var mf in asset.template.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                var r = mf.GetComponent<Renderer>();
                if (m == null || r == null) continue;
                var col = r.sharedMaterial.color;
                var to = asset.template.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                int at = v.Count;
                var n = m.normals;
                var p = m.vertices;
                for (int i = 0; i < p.Length; i++)
                {
                    v.Add(to.MultiplyPoint3x4(p[i]));
                    float lit = i < n.Length ? 0.80f + 0.20f * Mathf.Max(Mathf.Abs(n[i].z), n[i].y) : 1;
                    c.Add(new Color(col.r * lit, col.g * lit, col.b * lit, 1));
                }
                foreach (int i in m.triangles) tri.Add(at + i);
            }
            mesh = new Mesh { name = "jackpot " + name };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return jkMeshes[name] = mesh;
        }

        // Things of his thrown out of (x, y) round `dir`, turning over as they fall. kind: "cards" (any suit), or a prop's name.
        void Toss(string kind, float x, float y, int n, Vector2 dir, float spread, float speed, float size, float life = 34, float fall = 0.07f, float z = -2.6f)
        {
            if (lowFx) n = (n + 2) / 3;
            float a0 = Mathf.Atan2(dir.y, dir.x);
            bool cards = kind == "cards";
            for (int i = 0; i < n; i++)
            {
                var mesh = JkMesh(cards ? JkSuits[Random.Range(0, 4)] : kind);
                if (mesh == null) return;
                float a = a0 + Random.Range(-spread, spread), sp = speed * Random.Range(0.45f, 1.1f), lf = life * Random.Range(0.75f, 1.2f), big = size * Random.Range(0.8f, 1.15f);
                var v = new Vector3(Mathf.Cos(a), Mathf.Sin(a), Random.Range(-0.12f, 0.12f)) * sp;
                var p0 = new Vector3(x, y, z + Random.Range(-1.5f, 1.5f));
                var turn = Quaternion.Euler(Random.Range(-40f, 40f), Random.Range(0f, 360f), Random.Range(-50f, 50f));
                var spin = new Vector3(cards ? 5 : 13, cards ? 14 : 4, cards ? 4 : 9) * Random.Range(0.6f, 1.3f) * (Random.value < 0.5f ? -1 : 1);
                float drag = cards ? 0.035f : 0.008f; // (a card floats down, a coin drops)
                MeshFx(mesh, Color.white, false, lf, (fx, t) =>
                {
                    float f = t * lf, gone = drag > 0.02f ? (1 - Mathf.Exp(-drag * f)) / drag : f;
                    fx.go.transform.localPosition = p0 + v * gone + new Vector3(cards ? Mathf.Sin(f * 0.16f + a) * 0.8f : 0, -fall * (cards ? 0.45f : 1) * f * f, 0);
                    fx.go.transform.localRotation = turn * Quaternion.Euler(spin * f);
                    fx.go.transform.localScale = Vector3.one * big * (t < 0.75f ? Mathf.Min(1, 0.4f + f * 0.3f) : Mathf.Max(0.02f, 1 - (t - 0.75f) / 0.25f));
                }, vertexColors: true);
            }
        }

        // A bang with his cards, chips or coins in it.
        void JkBang(float x, float y, float size, Color main, string bits, int n)
        {
            Flash(x, y, main, size * 1.5f, 11, 0.8f);
            StarBurst(x, y, JkPale, size * 1.15f, 9);
            StarBurst(x, y, main, size * 1.6f, 12, -2.9f);
            ShockRing(x, y, size * 2.1f, 13, main, false);
            Toss(bits, x, y, n, Vector2.up, Mathf.PI, 0.9f + size * 0.10f, 2.6f + size * 0.10f, 34);
            shakeRequest = Mathf.Max(shakeRequest, size * 0.16f);
        }

        // Wind: rings and streaks one way.
        void JkGust(float x, float y, Vector2 dir, float k)
        {
            ShockCones(x, y, dir, 17 * k, 0.8f, JkGold);
            for (int i = 0; i < 3; i++)
            {
                float at = i * 5 * k;
                Later(i * 2, () => ShockRing(x + dir.x * at, y + dir.y * at, (9 + 3 * i) * k, 11, new Color(JkGold.r, JkGold.g, JkGold.b, 0.32f), false));
            }
            DirDust(x, y - 6 * k, dir.x == 0 ? 1 : dir.x, 5, 2.4f * k, 0.8f * k);
            shakeRequest = Mathf.Max(shakeRequest, 1.6f * k);
        }

        // What comes out of a rubbish bag.
        void JkLitter(float x, float y, float k)
        {
            Smoke(x, y, 6 * k);
            Debris(x, y, Mathf.RoundToInt(6 * k), 0.9f * k, 1.3f * k);
            Toss("cards", x, y, Mathf.RoundToInt(3 * k), Vector2.up, 1.3f, 1.6f, 2.6f, 36);
            ShockRing(x, y, 15 * k, 12, new Color(0.72f, 0.66f, 0.82f), false);
            shakeRequest = Mathf.Max(shakeRequest, 2.4f * k);
        }

        // One-shots; true if the event is fully handled here.
        bool JackpotEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, fx = x + (float)e.dx, fy = y + (float)e.dy, v = Mathf.Max(0.4f, (float)e.r), h = HeightOf(e.port), way = FxFighter(e.port)?.facing ?? 1;
            switch (e.type)
            {
                // --- his moves' own (moves.py) ---
                case "jackCards": Toss("cards", fx, fy, 4, new Vector2(way, 0.5f).normalized, 0.7f, 1.8f, 3.0f, 26); return true;
                case "jackBurst": JkBang(fx, fy, 7 * v, JkGold, "cards", (int)(6 * v)); return true;
                case "jackCoinsUp":
                    Toss("coin", fx, fy, 16, Vector2.up, 0.42f, 3.6f, 2.0f, 40, 0.09f);
                    Flash(fx, fy, JkGold, 16, 8, 0.6f);
                    return true;
                case "jackFirework":
                    JkBang(fx, fy, 9 * v, JkGold, "coin", 22);
                    Sparks(fx, fy, JkGold, 20, 3.2f, 26);
                    Sparks(fx, fy, JkRed, 10, 2.4f, 26);
                    return true;
                case "jackRingOut":
                    ShockRing(fx, fy, 38, 14, JkGold, true);
                    ShockRing(fx, fy + 1, 26, 11, JkRed, true);
                    DirDust(fx + 6, fy, 1, 7, 2.6f, 0.9f);
                    DirDust(fx - 6, fy, -1, 7, 2.6f, 0.9f);
                    Toss("chip", fx, fy + 2, 8, Vector2.up, 1.35f, 2.4f, 2.2f, 30);
                    shakeRequest = Mathf.Max(shakeRequest, 2.4f);
                    return true;
                case "jackChipBurst": JkBang(fx, fy, 7 * v, JkGold, "chip", 9); return true;
                case "jackChipUp": Toss("chip", fx, fy, 5, Vector2.up, 0.35f, 2.8f, 2.2f, 26); return true;
                case "jackChipSlam":
                    ShockRing(fx, fy, 27, 13, JkGold, true);
                    FloorCrack(fx, fy, 7);
                    Toss("chip", fx, fy + 1, 8, Vector2.up, 1.2f, 2.2f, 2.3f, 30);
                    Debris(fx, fy, 5, 0.8f, 1.1f);
                    shakeRequest = Mathf.Max(shakeRequest, 2.8f);
                    return true;
                case "jackSnare": StarBurst(fx, fy, JkGold, 7, 9); return true;
                case "jackChipUnder": case "jackTable": case "jackSlotUnder": case "jackMiniSlot": case "jackSeat": // out of nowhere
                    Smoke(fx, fy + 1.5f, 5);
                    StarBurst(fx, fy + 3, JkGold, 6, 9);
                    return true;
                case "jackChipBoom": JkBang(fx, fy, 12 * v, JkGold, "chip", 14); return true;
                case "jackCoinsBoom":
                    JkBang(fx, fy, 8 * v, JkGold, "coin", (int)(18 * v));
                    Sparks(fx, fy, JkGold, 14, 2.8f, 22);
                    return true;
                case "jackTableBreak":
                    Debris(fx, fy, 11, 1.4f, 1.9f);
                    Toss("chip", fx, fy + 2, 9, Vector2.up, 1.0f, 2.6f, 2.2f, 34);
                    Toss("cards", fx, fy + 2, 6, Vector2.up, 1.0f, 2.2f, 2.8f, 40);
                    ShockRing(fx, y + 0.4f, 24, 12, JkPale, true);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    return true;
                case "jackScatter": Toss("cards", fx, fy, 14, Vector2.up, 1.5f, 2.4f, 2.9f, 32); return true;
                case "jackDicePops":
                    foreach (int s in new[] { 1, -1 }) JkBang(fx + 9 * s, fy + 1.5f, 5, JkGold, "die", 2);
                    return true;
                case "jackDeckUp": Toss("cards", fx, fy, 12, Vector2.up, 0.7f, 2.6f, 2.8f, 34); StarBurst(fx, fy, JkGold, 12, 12); return true;
                case "jackWheel":
                    ShockRing(fx, fy, 62, 20, JkGold, true);
                    Dust(fx, fy, 10, 24);
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    return true;
                case "jackWheelBoom":
                    JkBang(fx, fy, 18 * v, JkGold, "chip", 26);
                    Toss("coin", fx, fy, 26, Vector2.up, 1.3f, 3.6f, 2.2f, 46);
                    ShockRing(fx, y + 0.4f, 84, 20, JkRed, true);
                    FloorCrack(fx, y, 15);
                    shakeRequest = Mathf.Max(shakeRequest, 6);
                    return true;
                case "jackGold": GoldCard(fx, fy, way); return true;
                case "jackShower":
                    for (int i = 0; i < 6; i++) { int k = i; Later(i * 5, () => Toss(k % 2 == 0 ? "coin" : "cards", fx + Random.Range(-34f, 34f), fy + 8, 7, Vector2.down, 0.5f, 0.8f, 2.4f, 62, 0.03f)); }
                    return true;
                case "jackGust": JkGust(fx, fy, new Vector2(Mathf.Sign((float)e.dx), 0), v); return true;
                case "jackGustUp": JkGust(fx, fy, Vector2.up, v); return true;
                case "jackDust": Dust(fx, fy, 7, 5); Debris(fx, fy, 3, 0.7f, 0.9f); return true;
                case "jackLitter": JkLitter(fx, fy, v); return true;

                // --- the sim's (Engine/Jackpot.cs) ---
                case "diceLand":
                {
                    var c = e.level <= 5 ? JkRed : e.level <= 8 ? JkGreen : JkGold;
                    CheatCode(x + (float)e.dx * 0.5f, y + 9, e.level.ToString(), c, 40, 2);
                    StarBurst(x, y + 2, c, 6, 10);
                    if (e.hits > 0) StarBurst(x + (float)e.dx, y + 2, c, 6, 10);
                    return true;
                }
                case "dicePop": JkBang(x, y + 2, 5, JkGreen, "cards", 3); return true;
                case "cardDealt": StarBurst(x, y, e.shot >= 52 ? JkPlum : JkGold, 6 + 4 * (e.shot % 13) / 12f, 8); return true;
                case "jokerGrab":
                    Smoke(x, y, 7);
                    StarBurst(x, y, JkPlum, 16, 12);
                    CheatCode(x, y + 16, "HA HA HA", JkPlum, 48, 2);
                    return true;
                case "jokerLetGo": JkBang(x, y, 9, JkPlum, "joker", 5); return true;
                case "slotSpin": Sparks(x + way * 9.5f, y + 14, JkGold, 6, 1.6f, 14); return true;
                case "slotPays":
                    Toss("coin", x + way * 6, y + 5, 22, new Vector2(-way * 0.35f, 1).normalized, 0.6f, 2.8f, 2.0f, 44, 0.08f);
                    Flash(x + way * 9.5f, y + 12, JkGold, 30, 14, 0.8f);
                    StarBurst(x + way * 9.5f, y + 14, JkPale, 20, 12);
                    CheatCode(x, y + 34, "JACKPOT!", JkGold, 50, 2);
                    return true;
                case "slotLoses": Smoke(x + way * 9.5f, y + 14, 4); return true;
                case "junkOn": StarBurst(x + way * 5, y, JkGold, 11, 12); Toss("coin", x + way * 5, y, 5, Vector2.up, 1, 1.6f, 1.7f, 24); return true;
                case "junkWorn": Debris(x + way * 7, y, 2, 0.6f, 0.9f); return true;
                case "junkGone":
                    Debris(x + way * 6, y, 9, 1.0f, 1.5f);
                    Smoke(x + way * 6, y, 6);
                    return true;
                case "brollyUp": JkGust(x, y, Vector2.up, 0.45f); return true;
                case "brollyDown": return true;
            }
            return false;
        }

        // The golden card of his Circuit Breaker, all the way across.
        void GoldCard(float x, float y, float way)
        {
            var mesh = JkMesh("spade");
            Flash(x, y, JkGold, 34, 12, 0.9f);
            StarBurst(x, y, JkPale, 26, 12);
            ShockCones(x, y, new Vector2(way, 0), 20, 1.1f, JkGold);
            shakeRequest = Mathf.Max(shakeRequest, 3);
            if (mesh != null)
                MeshFx(mesh, new Color(1f, 0.86f, 0.42f), false, 13, (fx, t) =>
                {
                    fx.go.transform.localPosition = new Vector3(x + way * 46 * t, y, -3);
                    fx.go.transform.localRotation = Quaternion.Euler(0, t * 900, 0);
                    fx.go.transform.localScale = Vector3.one * 11 * Mathf.Min(1, 0.5f + t * 4) * (t < 0.85f ? 1 : (1 - t) / 0.15f + 0.02f);
                }, vertexColors: true);
            for (int i = 1; i < 6; i++) { float at = x + way * 8 * i; Later(i * 2, () => { StarBurst(at, y, JkGold, 9, 9); Sparks(at, y, JkGold, 5, 1.8f, 14); }); }
        }

        // A thrown thing of his ending where it is.
        public void JkSpent(float x, float y, float r, string visual)
        {
            if (visual == "jackpot_deckcard") { StarBurst(x, y, JkGold, 5, 6); if (Random.value < 0.35f) Toss("cards", x, y, 1, Vector2.up, 1.4f, 1.2f, 2.4f, 20); }
            else if (visual == "jackpot_card") { StarBurst(x, y, JkGold, r * 2, 7); }
            else if (visual == "jackpot_joker") StarBurst(x, y, JkPlum, r * 3, 9);
        }

        // --- what goes on as long as it goes on ------------------------------------------------------------------------------------------
        class Reels { public GameObject go; public SpriteRenderer[] icon = new SpriteRenderer[9]; public Renderer[] cell = new Renderer[9]; public Transform hold; public float size; }
        readonly Dictionary<int, Reels> jkReels = new Dictionary<int, Reels>();
        readonly Dictionary<int, GameObject> jkJokers = new Dictionary<int, GameObject>();
        static readonly int[][] JkLines = { new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 }, new[] { 0, 4, 8 }, new[] { 6, 4, 2 } };

        static Sprite JkIcon(int what)
        {
            string name = what == SimWorld.Umbrella ? "umbrella" : what == SimWorld.Lid ? "lid" : "bag";
            if (jkIcons.TryGetValue(name, out var s) && s != null) return s;
            string path = Path.Combine(Application.streamingAssetsPath, "ui", "kit", "broadcast", "v5", "icon-" + name + ".png");
            if (!File.Exists(path)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            tex.LoadImage(File.ReadAllBytes(path));
            return jkIcons[name] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.height);
        }

        Reels MakeReels()
        {
            var r = new Reels { go = new GameObject("Jackpot reels") };
            r.go.transform.SetParent(root, false);
            r.hold = r.go.transform;
            int layer = 0;
            void Quad(Vector3 at, Vector2 size, Color c, out Renderer rend)
            {
                var q = Mats.Primitive(PrimitiveType.Quad, r.hold, Mats.Unlit(c));
                q.transform.localPosition = at;
                q.transform.localScale = new Vector3(size.x, size.y, 1);
                rend = q.GetComponent<Renderer>();
                rend.sortingOrder = ++layer; // (see-through things are drawn far to near: said outright, or the top row ends up behind the board)
            }
            Quad(new Vector3(0, 0, 0.36f), new Vector2(3.55f, 3.55f), JkGold, out _);
            Quad(new Vector3(0, 0, 0.24f), new Vector2(3.34f, 3.34f), new Color(0.10f, 0.05f, 0.09f), out _);
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(i % 3 - 1, 1 - i / 3, 0) * 1.08f;
                Quad(at + Vector3.forward * 0.12f, Vector2.one, new Color(1f, 0.96f, 0.86f), out r.cell[i]);
                var g = new GameObject("icon");
                g.transform.SetParent(r.hold, false);
                g.transform.localPosition = at;
                g.transform.localScale = Vector3.one * 0.86f;
                r.icon[i] = g.AddComponent<SpriteRenderer>();
                r.icon[i].color = new Color(0.16f, 0.10f, 0.20f);
                r.icon[i].sortingOrder = 20;
            }
            foreach (var t in r.go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer;
            return r;
        }

        void JackpotLoops(SimWorld w)
        {
            foreach (var f in w.fighters)
            {
                var s = GameData.Character(f)?.jackpot;
                if (s == null) continue;
                bool pays = f.move == s.slot.win && f.stateFrame < 20, loses = f.move == s.slot.lose && f.stateFrame < 14;
                bool on = f.IsActive && f.state == FState.SPECIAL && (f.move == s.slot.move && f.stateFrame >= 6 || pays || loses);
                if (on && !jkReels.ContainsKey(f.port)) jkReels[f.port] = MakeReels();
                if (jkReels.TryGetValue(f.port, out var r))
                {
                    r.size = Mathf.MoveTowards(r.size, on ? 1 : 0, 0.12f);
                    if (r.size <= 0) { Object.Destroy(r.go); jkReels.Remove(f.port); }
                    else if (on)
                    {
                        r.hold.localPosition = new Vector3((float)f.x + f.facing * 9.5f, (float)f.y + 27, -6);
                        int line = f.move == s.slot.move ? -1 : SimWorld.PayLine(f);
                        for (int i = 0; i < 9; i++)
                        {
                            int col = i % 3, stops = s.slot.stop - 22 + 9 * col;
                            bool spinning = f.move == s.slot.move && f.stateFrame < stops, before = f.move == s.slot.move && f.stateFrame < s.slot.pull;
                            int what = before ? 1 + (i + i / 3) % 3 : spinning ? 1 + (f.stateFrame / 3 + i / 3 + col) % 3 : Mathf.Max(1, SimWorld.Picture(f, i));
                            r.icon[i].sprite = JkIcon(what);
                            float roll = spinning && !before ? (f.stateFrame % 3 / 3f - 0.33f) * 0.5f : 0;
                            r.icon[i].transform.localPosition = new Vector3(col - 1, 1 - i / 3 - roll, 0) * 1.08f;
                            bool lit = line >= 0 && System.Array.IndexOf(JkLines[line], i) >= 0;
                            bool flash = lit && (PostFx.reducedMotion || f.stateFrame / 4 % 2 == 0);
                            r.icon[i].transform.localScale = Vector3.one * (lit ? 0.98f : 0.86f);
                            r.cell[i].sharedMaterial.color = flash ? JkGold : loses ? new Color(0.62f, 0.58f, 0.60f) : new Color(1f, 0.96f, 0.86f);
                        }
                    }
                    if (r.size > 0) r.hold.localScale = Vector3.one * 4.1f * Mathf.SmoothStep(0, 1, r.size);
                }
                if (!f.IsActive || f.hitlag > 0 || f.state != FState.SPECIAL) continue;
                if (f.move == s.barrage.move && f.stateFrame > 10 && f.stateFrame < 84 || f.move == "breaker" && f.stateFrame < 20) // his eyes
                    if (w.frame % 3 == 0)
                        foreach (var b in new[] { "ball.l", "ball.r" })
                            if (bonePos?.Invoke(f.port, b) is Vector3 at) Flash(at.x, at.y, JkGold, 3.4f, 6, 0.7f);
                if (f.move == s.wheel.move && f.stateFrame > 14 && f.stateFrame < 84 && w.frame % 5 == 0)
                {
                    ShockRing((float)f.x, (float)f.y + 0.6f, 52, 12, w.frame % 10 == 0 ? JkGold : JkRed, true);
                    float a = Random.value * Mathf.PI * 2;
                    Toss("chip", (float)f.x + Mathf.Cos(a) * 20, (float)f.y + 2, 1, new Vector2(-Mathf.Cos(a), 0.8f), 0.3f, 1.4f, 2.1f, 26);
                }
            }
            foreach (var v in w.fighters) // somebody a joker has hold of
            {
                var by = v.psyHold > 0 && v.psyHoldBy >= 0 && v.IsActive ? FxFighter(v.psyHoldBy) : null;
                bool on = by != null && GameData.Character(by)?.jackpot != null;
                jkJokers.TryGetValue(v.port, out var go);
                if (!on) { if (go != null) Object.Destroy(go); jkJokers.Remove(v.port); continue; }
                if (go == null)
                {
                    var asset = ModelLibrary.Get("assets/models/props/jackpot_joker.glb");
                    if (asset == null) continue;
                    go = asset.Instantiate(root);
                    foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer;
                    jkJokers[v.port] = go;
                }
                float h = HeightOf(v.port), laugh = Mathf.Abs(Mathf.Sin(w.frame * 0.35f));
                go.transform.localPosition = new Vector3((float)v.x, (float)v.y + h * (0.62f + 0.05f * laugh), 5);
                go.transform.localRotation = Quaternion.Euler(0, 0, 9 * Mathf.Sin(w.frame * 0.18f));
                go.transform.localScale = Vector3.one * h * (1.35f + 0.06f * laugh);
                if (w.frame % 14 == 0) StarBurst((float)v.x + Random.Range(-6f, 6f), (float)v.y + h * Random.Range(0.3f, 1.1f), JkPlum, 5, 10);
            }
        }

        // Held by a joker (or in Kurenai's red phase), not by Darwin's mind (whose cage would be drawn round them).
        bool HeldByJoker(Fighter f) => f.psyHold > 0 && f.psyHoldBy >= 0 && FxFighter(f.psyHoldBy) is Fighter by && (GameData.Character(by)?.jackpot != null || GameData.Character(by)?.kurenai != null);

        // The wind off his umbrella, as it goes.
        public void JkBreeze(float x, float y, Vector2 vel, float r)
        {
            ShockRing(x, y, r * 2.6f, 9, new Color(JkWind.r, JkWind.g, JkWind.b, 0.45f), false);
            if (vel.sqrMagnitude > 0.01f) DirSparks(x, y, JkWind, 3, 2.2f, vel.normalized, 0.35f, 10);
        }

        void ClearJackpot()
        {
            foreach (var r in jkReels.Values) if (r.go != null) Object.Destroy(r.go);
            foreach (var g in jkJokers.Values) if (g != null) Object.Destroy(g);
            jkReels.Clear();
            jkJokers.Clear();
        }
    }
}
