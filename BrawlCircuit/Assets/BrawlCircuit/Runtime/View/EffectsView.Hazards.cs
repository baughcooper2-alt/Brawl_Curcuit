// =============================================================================
// EffectsView.Hazards.cs - the stages' hazards as the player sees them (Sim/Engine/Hazards.cs):
//   * announced first: a mark on the deck where a column or a crate will strike, filling up as it comes; or a warning sign
//     at the side of the picture and chevrons on the deck for something about to come through
//   * the thing itself: the models of models/stages/hazards.glb (a drone, a crate, a sign, a buggy, a rocket, a wave: built
//     by tools/stages/hazards.py) or a column of light or water (Hazard.shader)
//   * what it leaves: splinters, glass, sparks, spray, dust
// Drawn from the sim's state between two ticks; the events only set off the one-shots. Presentation only.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        class HazardLook { public Color main, hot; public string model; public float puff; }
        class HazardSeen { public GameObject go; public Transform model; public Material mark, back, front, sign, lane, own; public GameObject markGo, backGo, frontGo, signGo, laneGo; public float puff; public bool wanted; }

        static readonly Color HazardRed = new Color(1f, 0.30f, 0.20f), HazardGold = new Color(1f, 0.78f, 0.20f);
        static readonly Dictionary<string, HazardLook> HazardLooks = new Dictionary<string, HazardLook>
        {
            { "laser", new HazardLook { main = new Color(0.12f, 0.86f, 1f), hot = Color.white } },
            { "drone", new HazardLook { main = HazardGold, hot = Color.white, model = "Drone" } },
            { "crate", new HazardLook { main = HazardGold, hot = Color.white, model = "Crate" } },
            { "sign", new HazardLook { main = new Color(1f, 0.25f, 0.62f), hot = Color.white, model = "Sign" } },
            { "buggy", new HazardLook { main = HazardGold, hot = Color.white, model = "Buggy" } },
            { "firework", new HazardLook { main = new Color(1f, 0.62f, 0.20f), hot = new Color(1f, 0.95f, 0.72f), model = "Rocket" } },
            { "geyser", new HazardLook { main = new Color(0.44f, 0.86f, 0.96f), hot = new Color(0.94f, 1f, 1f) } },
            { "wave", new HazardLook { main = new Color(0.35f, 0.85f, 0.90f), hot = Color.white, model = "Wave" } },
        };
        static readonly Color[] FireworkColors = { new Color(1f, 0.42f, 0.36f), new Color(1f, 0.82f, 0.32f), new Color(0.42f, 0.95f, 0.78f), new Color(0.72f, 0.56f, 1f) };

        static GlbAsset hazardSet;
        static bool hazardSetRead;
        static Shader hazardShader;
        static Mesh hazardQuad;
        readonly Dictionary<int, HazardSeen> hazardSeen = new Dictionary<int, HazardSeen>();
        static string HazardFile => Path.Combine(Application.streamingAssetsPath, "models", "stages", "hazards.glb");

        static GlbAsset HazardSet()
        {
            if (hazardSetRead) return hazardSet;
            hazardSetRead = true;
            if (!File.Exists(HazardFile)) return null;
            // (lit as the stages' own sets are, a little brighter: they matter more than what is behind them)
            var shader = Shader.Find("BrawlCircuit/SceneryLit");
            hazardSet = GlbLoader.Load(HazardFile, (tex, col) =>
            {
                if (tex == null || shader == null) return Mats.Unlit(new Color(1f, 0.25f, 0.62f));
                var m = new Material(shader) { mainTexture = tex, color = new Color(1.3f, 1.3f, 1.3f, 1) };
                m.SetVector("_Haze", new Vector4(0, 1, 0, 0));
                m.SetVector("_MistY", new Vector4(-1e9f, -2e9f, 0, 0));
                return m;
            });
            return hazardSet;
        }

        // For reading ahead (GameLoop.Loading.cs).
        public static void HazardFiles(List<(string, bool, System.Action)> into)
        {
            if (!hazardSetRead) into.Add((HazardFile, false, () => HazardSet()));
        }

        static Mesh HazardQuad()
        {
            if (hazardQuad != null) return hazardQuad;
            hazardQuad = new Mesh { name = "hazardQuad", hideFlags = HideFlags.HideAndDontSave };
            hazardQuad.vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(0.5f, 1, 0), new Vector3(-0.5f, 1, 0) }; // (its foot at the origin)
            hazardQuad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            hazardQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            hazardQuad.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
            return hazardQuad;
        }

        GameObject HazardCard(HazardSeen s, int kind, Color main, Color hot, out Material m)
        {
            if (hazardShader == null) hazardShader = Shader.Find("BrawlCircuit/Hazard");
            var go = new GameObject("hazardCard" + kind);
            go.transform.SetParent(s.go.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = HazardQuad();
            m = new Material(hazardShader);
            m.SetFloat("_Kind", kind);
            m.SetColor("_Color", main);
            m.SetColor("_Hot", hot);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        static void SetCard(GameObject go, Material m, Vector3 at, float w, float h, float t, float grow, float alpha, bool flat = false)
        {
            bool on = alpha > 0.004f;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            go.transform.localPosition = flat ? at - new Vector3(0, 0, h / 2) : at;
            go.transform.localRotation = flat ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
            go.transform.localScale = new Vector3(w, h, 1);
            m.SetVector("_Size", new Vector4(w, h, 0, 0));
            m.SetFloat("_T", t);
            m.SetFloat("_Grow", grow);
            m.SetFloat("_Alpha", alpha);
        }

        HazardSeen HazardMake(HazardDef d, HazardLook look)
        {
            var s = new HazardSeen { go = new GameObject("hazard " + d.art) };
            s.go.transform.SetParent(root, false);
            bool passing = d.kind == "cross" || d.kind == "wave";
            if (passing)
            {
                s.signGo = HazardCard(s, 4, HazardGold, Color.white, out s.sign);
                s.laneGo = HazardCard(s, 5, HazardGold, HazardRed, out s.lane);
            }
            else s.markGo = HazardCard(s, 3, HazardRed, HazardGold, out s.mark);
            if (d.kind == "column")
            {
                int kind = d.art == "geyser" ? 1 : d.art == "firework" ? 2 : 0;
                s.backGo = HazardCard(s, kind, look.main, look.hot, out s.back);
                if (kind != 2) s.frontGo = HazardCard(s, kind, look.main, look.hot, out s.front);
            }
            if (d.art == "drone") s.backGo = HazardCard(s, 6, look.main, new Color(1f, 0.95f, 0.78f), out s.back);
            var set = look.model != null ? HazardSet() : null;
            if (set != null)
            {
                var holder = new GameObject("model").transform;
                holder.SetParent(s.go.transform, false);
                var all = set.Instantiate(holder);
                foreach (var r in all.GetComponentsInChildren<Renderer>(true))
                    if (!r.name.StartsWith(look.model) && !(r.transform.parent != null && r.transform.parent.name.StartsWith(look.model))) UnityEngine.Object.Destroy(r.gameObject);
                    else r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (d.art == "drone") // (painted dark, like the stages: lifted, so it stands out from the crowd)
                    foreach (var r in all.GetComponentsInChildren<Renderer>(true))
                        if (r.name.StartsWith(look.model))
                        {
                            var bright = r.material; // (its own copy)
                            if (bright.HasProperty("_Color")) bright.SetColor("_Color", new Color(3.4f, 3.2f, 2.9f, 1));
                            s.own = bright;
                        }
                s.model = holder;
                holder.gameObject.SetActive(false);
            }
            return s;
        }

        // Every frame: a: how far between the last two ticks. frames: how many 60ths have gone by.
        public void UpdateHazards(SimWorld w, float a, float frames)
        {
            var d = w.hazards ? w.Stage.hazard : null;
            if (d == null || w.hazardRuns.Count == 0)
            {
                if (hazardSeen.Count > 0) ClearHazards();
                return;
            }
            if (!HazardLooks.TryGetValue(d.art ?? "", out var look)) look = HazardLooks["laser"];
            var deck = w.Stage.solids[0];
            float floor = (float)deck.y2;
            foreach (var s in hazardSeen.Values) s.wanted = false;
            foreach (var r in w.hazardRuns)
            {
                if (!hazardSeen.TryGetValue(r.uid, out var s)) hazardSeen[r.uid] = s = HazardMake(d, look);
                s.wanted = true;
                DrawHazard(d, r, s, look, deck, floor, r.age - 1 + a, a, frames);
            }
            List<int> gone = null;
            foreach (var kv in hazardSeen) if (!kv.Value.wanted) (gone ??= new List<int>()).Add(kv.Key);
            if (gone != null) foreach (int id in gone) { DropHazard(hazardSeen[id]); hazardSeen.Remove(id); }
        }

        void DrawHazard(HazardDef d, HazardRun r, HazardSeen s, HazardLook look, Solid deck, float floor, float age, float a, float frames)
        {
            float x = (float)r.x, y = (float)r.y, wide = (float)d.w, tall = (float)d.h, warn = d.warn, live = age - warn;
            float into = Mathf.Clamp01(age / warn);
            float t = clock;
            s.puff += frames;
            bool struck = live >= 0;

            if (d.kind == "cross" || d.kind == "wave")
            {
                if (struck) x -= r.dir * (float)d.speed * (1 - a);
                // announced: the sign blinks at the side it comes from (steady when things are kept calm), the chevrons run its way
                var v = viewRect != null ? viewRect() : new Rect(-150, -20, 300, 170);
                float size = v.height * 0.12f, blink = BrawlCircuit.Render.PostFx.reducedMotion ? 1 : 0.72f + 0.28f * Mathf.Sin(age * 0.42f);
                float show = struck ? Mathf.Clamp01(1 - live / 14) : Mathf.Clamp01(age / 6);
                float pop = 1 + 0.35f * Mathf.Clamp01(1 - age / 10);
                float sx = r.dir > 0 ? v.xMin + size * 1.05f : v.xMax - size * 1.05f;
                float sy = Mathf.Clamp(floor + tall * 0.5f + size * 0.4f, v.yMin + size * 1.1f, v.yMax - size * 1.6f);
                SetCard(s.signGo, s.sign, new Vector3(sx, sy, -3), size * pop, size * pop, t, 1, show * blink);
                SetCard(s.laneGo, s.lane, new Vector3((float)(deck.x1 + deck.x2) / 2, floor + 0.35f, 0), (float)(deck.x2 - deck.x1), 24, t, 1, show, true);
                s.laneGo.transform.localScale = Vector3.Scale(s.laneGo.transform.localScale, new Vector3(r.dir, 1, 1));
                if (s.model == null) return;
                s.model.gameObject.SetActive(struck);
                if (s.backGo != null && !struck) s.backGo.SetActive(false);
                if (!struck) return;
                float bob = d.art == "drone" ? Mathf.Sin(age * 0.16f) * 0.8f : d.art == "buggy" ? Mathf.Abs(Mathf.Sin(age * 0.45f)) * 0.9f : Mathf.Sin(age * 0.12f) * 0.7f;
                float lean = d.art == "drone" ? -9 : d.art == "buggy" ? Mathf.Sin(age * 0.45f) * 2.2f : 0;
                s.model.localPosition = new Vector3(x, y + bob, d.art == "wave" ? 2 : 0);
                s.model.localRotation = Quaternion.Euler(0, r.dir > 0 ? 0 : 180, 0) * Quaternion.Euler(0, 0, lean);
                if (s.backGo != null)
                {
                    // (its lights: seen against a dark hall and a bright crowd alike)
                    SetCard(s.backGo, s.back, new Vector3(x, y + bob + tall * 0.5f - 21, 6), 74, 42, t, 1, BrawlCircuit.Render.PostFx.reducedMotion ? 0.8f : 0.8f + 0.12f * Mathf.Sin(age * 0.3f));
                    s.backGo.transform.localScale = Vector3.Scale(s.backGo.transform.localScale, new Vector3(r.dir, 1, 1));
                }
                bool onDeck = x > deck.x1 - 2 && x < deck.x2 + 2;
                if (d.art == "wave" && s.puff > 2.2f)
                {
                    s.puff = 0;
                    Spray(x + r.dir * wide * 0.30f, y + tall * 0.95f, r.dir > 0 ? 62 : 118, 40, 3, 1.6f, new Color(0.86f, 0.98f, 1f), 22, 1.1f, 0.07f);
                    if (onDeck) Smoke(x + r.dir * wide * 0.45f, floor + 1.5f, 4.5f);
                }
                else if (d.art == "buggy" && onDeck && s.puff > 2.4f)
                {
                    s.puff = 0;
                    Dust(x - r.dir * wide * 0.42f, floor, 3, 5);
                }
                return;
            }

            // where it will strike: the mark on the deck, gone a moment after
            float mw = (d.kind == "drop" ? (float)d.burst * 2 : wide) * 1.25f;
            float fade = struck && d.kind == "column" ? Mathf.Clamp01(1 - live / 8) : r.burstAge >= 0 ? 0 : Mathf.Clamp01(age / 6);
            float fall = d.kind == "drop" ? warn + 150f / (float)d.speed : warn;
            SetCard(s.markGo, s.mark, new Vector3(x, floor + 0.4f, 0), mw, mw, t, Mathf.Clamp01(age / fall), fade, true);

            if (d.kind == "drop")
            {
                if (s.model == null) return;
                bool falling = struck && r.burstAge < 0;
                s.model.gameObject.SetActive(falling);
                if (falling)
                {
                    s.model.localPosition = new Vector3(x, y + (float)d.speed * (1 - a), 0);
                    s.model.localRotation = Quaternion.Euler(0, d.art == "sign" ? 0 : 28, Mathf.Sin(age * 0.11f + r.uid) * (d.art == "sign" ? 13 : 7));
                    if (d.art == "sign" && s.puff > 5) { s.puff = 0; Sparks(x - 5, y + tall, HazardGold, 3, 1.4f, 14); }
                }
                return;
            }

            // a column: up in a few ticks, gone in a few
            float upTicks = d.art == "firework" ? d.live * 0.8f : 6, grow = Mathf.Clamp01((live + 1) / upTicks), gone = Mathf.Clamp01((live - d.live) / (d.art == "geyser" ? 14f : 8f));
            float show2 = struck ? 1 - gone : 0;
            switch (d.art)
            {
                case "geyser":
                {
                    if (!struck && s.puff > 7 - 4 * into) { s.puff = 0; Smoke(x + UnityEngine.Random.Range(-0.35f, 0.35f) * wide, floor + 1, 3 + 3 * into); Sparks(x, floor + 1, look.hot, 2, 0.8f + into, 14); }
                    float h = tall * 1.12f, g = (0.96f * grow + 0.03f * Mathf.Sin(age * 0.4f)) * (1 - gone * 0.55f);
                    SetCard(s.backGo, s.back, new Vector3(x, floor - 0.5f, 5), wide * 1.55f, h, t, g, show2);
                    SetCard(s.frontGo, s.front, new Vector3(x, floor - 0.5f, -7), wide * 1.2f, h * 0.9f, t + 40, g, show2 * 0.42f);
                    if (struck && gone <= 0 && s.puff > 3)
                    {
                        s.puff = 0;
                        Spray(x, floor + tall * g, 90, 130, 4, 2.0f, look.hot, 26, 1.1f, 0.08f);
                        Smoke(x + UnityEngine.Random.Range(-0.5f, 0.5f) * wide, floor + 1.5f, 5);
                    }
                    break;
                }
                case "firework":
                {
                    if (!struck && s.puff > 3) { s.puff = 0; Sparks(x, floor + 1, HazardGold, 3, 0.9f + into, 12); }
                    float g = 1 - (1 - grow) * (1 - grow), top = tall * g;
                    if (s.model != null)
                    {
                        s.model.gameObject.SetActive(!struck || grow < 1);
                        float shiver = struck ? 0 : Mathf.Sin(age * 1.7f) * 0.35f * into;
                        s.model.localPosition = new Vector3(x + shiver, floor + (struck ? top : 0), 0);
                        s.model.localRotation = Quaternion.identity;
                    }
                    SetCard(s.backGo, s.back, new Vector3(x, floor, 2), wide * 1.3f, tall, t, g, show2);
                    break;
                }
                default: // the test beam: a thin sighting line first, then all of it
                {
                    float thin = struck ? Mathf.Clamp01(0.25f + grow) * (1 - gone) : 0.07f + 0.05f * into;
                    float al = struck ? show2 : 0.35f + 0.4f * into;
                    SetCard(s.backGo, s.back, new Vector3(x, floor - 0.5f, 5), wide * 1.7f, tall * 1.4f, t, thin, al);
                    SetCard(s.frontGo, s.front, new Vector3(x, floor - 0.5f, -7), wide * 1.5f, tall * 1.4f, t + 17, thin, struck ? al * 0.4f : 0);
                    if (struck && gone <= 0 && s.puff > 2.5f) { s.puff = 0; Sparks(x, floor + 1, look.main, 4, 2.2f, 14); }
                    break;
                }
            }
        }

        // One-shots; true if the event is one of these.
        bool HazardEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y;
            var d = w.Stage.hazard;
            switch (e.type)
            {
                case "hazardWarn": return true;
                case "hazardGo":
                    if (e.id == "geyser")
                    {
                        FloorCrack(x, y, 9);
                        Debris(x, y, 9, 1.0f, 1.7f);
                        ShockRing(x, y, 20, 14, new Color(0.85f, 1f, 1f), true);
                        shakeRequest = Mathf.Max(shakeRequest, 2.4f);
                    }
                    else if (e.id == "laser")
                    {
                        Flash(x, y + 4, new Color(0.6f, 0.95f, 1f), 22, 10);
                        ShockRing(x, y, 18, 12, new Color(0.35f, 0.9f, 1f), true);
                        shakeRequest = Mathf.Max(shakeRequest, 2.2f);
                    }
                    else if (e.id == "firework")
                    {
                        Smoke(x, y + 2, 9);
                        var c = FireworkColors[Mathf.Abs((int)(x * 7)) % FireworkColors.Length];
                        float top = y + (float)(d?.h ?? 130);
                        Later((d?.live ?? 24) * 0.8f, () =>
                        {
                            Flash(x, top, c, 34, 14, 0.7f);
                            for (int k = 0; k < (lowFx ? 1 : 3); k++) Spray(x, top, 90, 360, 16, 3.4f - k * 0.9f, k == 1 ? Color.white : c, 46 - 6 * k, 1.5f, 0.035f);
                            ShockRing(x, top, 34, 18, c, false);
                        });
                    }
                    else if (e.id == "wave") shakeRequest = Mathf.Max(shakeRequest, 1.4f);
                    return true;
                case "hazardLand":
                    ShockRing(x, y, (float)(d?.burst ?? 17) * 1.5f, 14, Color.white, true);
                    FloorCrack(x, y, 10);
                    Debris(x, y + 3, lowFx ? 8 : 16, 1.25f, 2.0f);
                    Smoke(x - 5, y + 3, 8);
                    Smoke(x + 5, y + 3, 8);
                    if (e.id == "sign")
                    {
                        Flash(x, y + 6, new Color(1f, 0.45f, 0.75f), 26, 12);
                        Sparks(x, y + 5, new Color(1f, 0.62f, 0.86f), 22, 3f, 26);
                        Sparks(x, y + 5, HazardGold, 12, 2.4f, 20);
                    }
                    else Spray(x, y + 5, 90, 150, 14, 2.6f, new Color(0.80f, 0.56f, 0.30f), 34, 1.7f, 0.11f);
                    shakeRequest = Mathf.Max(shakeRequest, 3.4f);
                    return true;
                case "hazardHit":
                {
                    float p = Mathf.Clamp01((float)e.kb / 130f);
                    var c = HazardLooks.TryGetValue(e.id ?? "", out var look) ? look.main : HazardGold;
                    Flash(x, y, Color.white, 13 + 11 * p, 8);
                    Sheet(p > 0.4f ? "hit-spark-heavy" : "hit-spark-medium", x, y, 26 + 16 * p, Color.white);
                    ShockRing(x, y, 11 + 9 * p, 11, c, false);
                    float side = Mathf.Cos((float)e.angle * Mathf.Deg2Rad), up = Mathf.Sin((float)e.angle * Mathf.Deg2Rad);
                    BurstSparks(x, y, c, 14, 3.4f + 2 * p, new Vector2(side, up), 0.7f, 20, 1.2f);
                    Sparks(x, y, Color.white, 6, 2.2f, 14);
                    shakeRequest = Mathf.Max(shakeRequest, 1.6f + 3 * p);
                    return true;
                }
                case "hazardBlock":
                    Ring(x, y, new Color(0.75f, 0.92f, 1f), 15, 14);
                    Sparks(x, y, new Color(0.85f, 0.96f, 1f), 8, 1.8f, 14);
                    return true;
            }
            return false;
        }

        void DropHazard(HazardSeen s)
        {
            foreach (var m in new[] { s.mark, s.back, s.front, s.sign, s.lane, s.own }) if (m != null) UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(s.go);
        }

        void ClearHazards()
        {
            foreach (var s in hazardSeen.Values) DropHazard(s);
            hazardSeen.Clear();
        }
    }
}
