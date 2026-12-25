// =============================================================================
// EffectsView.Items.cs - what drops onto the stage to pick up (Sim/Engine/StageItems.cs), as seen: down under a parachute,
// lying there with a glint, in somebody's hand, thrown end over end, eaten, worn, in bits, going off.
// The things themselves: StreamingAssets/models/stages/items.glb (tools/stages/items.py), a node each.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        // node: its name in the file. tall: how high it stands. grip: how far under the hand its foot hangs when it's carried.
        class ItemLook { public string node, word; public Color main; public float tall, grip; }
        class ItemSeen { public GameObject go; public Transform model, chute; public bool wanted, held; public float turn, puff, swing, open = 1, born; public Vector3 at; }

        static readonly Color ItemGold = new Color(1f, 0.80f, 0.24f), ItemGreen = new Color(0.52f, 0.95f, 0.36f), ItemCyan = new Color(0.25f, 0.90f, 1f), ItemRed = new Color(1f, 0.36f, 0.28f);
        static readonly Dictionary<string, ItemLook> ItemLooks = new Dictionary<string, ItemLook>
        {
            { "snack", new ItemLook { node = "Snack", main = ItemGreen, tall = 9.4f } },
            { "cell", new ItemLook { node = "Cell", main = ItemCyan, tall = 12.5f } },
            { "boots", new ItemLook { node = "Boots", main = ItemRed, tall = 9, word = "SPEED UP" } },
            { "chair", new ItemLook { node = "Chair", main = new Color(0.82f, 0.90f, 1f), tall = 13.5f, grip = 11.5f } },
            { "boom", new ItemLook { node = "Boom", main = new Color(1f, 0.55f, 0.20f), tall = 11, grip = 10.6f } },
            { "bolt", new ItemLook { node = "Gold", main = ItemGold, tall = 13.6f } },
        };

        static GlbAsset itemSet;
        static bool itemSetRead;
        readonly Dictionary<int, ItemSeen> itemSeen = new Dictionary<int, ItemSeen>();
        readonly Dictionary<int, float> rushPuff = new Dictionary<int, float>();
        static string ItemFile => Path.Combine(Application.streamingAssetsPath, "models", "stages", "items.glb");

        static GlbAsset ItemSet()
        {
            if (itemSetRead) return itemSet;
            itemSetRead = true;
            if (!File.Exists(ItemFile)) return null;
            // (lit as the stages' own sets are, brighter: they're to be seen from across the stage)
            var shader = Shader.Find("BrawlCircuit/SceneryLit");
            itemSet = GlbLoader.Load(ItemFile, (tex, col) =>
            {
                if (tex == null || shader == null) return Mats.Unlit(new Color(col.r, col.g, col.b));
                var m = new Material(shader) { mainTexture = tex, color = new Color(1.5f, 1.5f, 1.5f, 1) };
                m.SetVector("_Haze", new Vector4(0, 1, 0, 0));
                m.SetVector("_MistY", new Vector4(-1e9f, -2e9f, 0, 0));
                return m;
            });
            return itemSet;
        }

        // For reading ahead (GameLoop.Loading.cs).
        public static void ItemFiles(List<(string, bool, System.Action)> into)
        {
            if (!itemSetRead) into.Add((ItemFile, false, () => ItemSet()));
        }

        // One node of the file (and what is named after it), alone under a holder of its own.
        static Transform ItemPart(GlbAsset set, Transform parent, string node)
        {
            var holder = new GameObject(node).transform;
            holder.SetParent(parent, false);
            var all = set.Instantiate(holder);
            foreach (var r in all.GetComponentsInChildren<Renderer>(true))
            {
                bool mine = r.name.StartsWith(node) || r.transform.parent != null && r.transform.parent.name.StartsWith(node);
                if (!mine) UnityEngine.Object.Destroy(r.gameObject);
                else r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return holder;
        }

        // Every frame. a: how far between the last two ticks. frames: how many 60ths have gone by.
        public void UpdateItems(SimWorld w, List<FighterView> views, float a, float frames)
        {
            Rushing(w, frames);
            if (w.stageItems.Count == 0 && itemSeen.Count == 0) return;
            var set = ItemSet();
            if (set == null) return;
            foreach (var s in itemSeen.Values) s.wanted = false;
            foreach (var it in w.stageItems)
            {
                var look = ItemLooks[StageItems.All[it.kind].id];
                if (!itemSeen.TryGetValue(it.uid, out var s))
                {
                    itemSeen[it.uid] = s = new ItemSeen { go = new GameObject("item " + look.node) };
                    s.go.transform.SetParent(root, false);
                    s.model = ItemPart(set, s.go.transform, look.node);
                }
                s.wanted = true;
                DrawItem(it, look, s, set, it.holder >= 0 && it.holder < views.Count ? views[it.holder] : null, it.holder >= 0 ? w.fighters[it.holder] : null, a, frames);
            }
            List<int> gone = null;
            foreach (var kv in itemSeen) if (!kv.Value.wanted) (gone ??= new List<int>()).Add(kv.Key);
            if (gone != null) foreach (int id in gone) { UnityEngine.Object.Destroy(itemSeen[id].go); itemSeen.Remove(id); }
        }

        void DrawItem(StageItem it, ItemLook look, ItemSeen s, GlbAsset set, FighterView by, Fighter f, float a, float frames)
        {
            s.puff += frames;
            s.born += frames;
            float x = (float)(it.x + it.vx * (a - 1)), y = (float)(it.y + (it.grounded ? 0 : it.vy * (a - 1)));
            var hand = by?.Bone(f.facing > 0 ? "hand.r" : "hand.l") ?? by?.Bone("hand.r");
            if (hand != null)
            {
                // hanging from the fist by its top, square on to the way they face; never through the floor
                var at = root.InverseTransformPoint(hand.position);
                float tilt = Mathf.Clamp((at.x - s.at.x) / Mathf.Max(frames, 0.2f) * -9, -38, 38);
                s.swing = Mathf.Lerp(s.swing, s.held ? tilt : 0, 1 - Mathf.Pow(0.8f, frames));
                s.held = true;
                s.at = at;
                s.model.localPosition = new Vector3(at.x, Mathf.Max(at.y, by.root.transform.localPosition.y + look.grip * 0.9f), at.z - 2.5f);
                s.model.localRotation = Quaternion.Euler(0, f.facing > 0 ? 0 : look.node == "Chair" ? 180 : 0, s.swing);
                foreach (Transform c in s.model) c.localPosition = new Vector3(0, -look.grip, 0);
                s.model.localScale = Vector3.one * 0.9f;
                s.turn = 0;
                Show(s, true);
                return;
            }
            if (s.held) { s.held = false; foreach (Transform c in s.model) c.localPosition = Vector3.zero; }

            // about its middle in the air, on its foot lying down
            float half = look.tall / 2, spin = 0;
            if (it.flying) { s.turn -= Mathf.Sign((float)it.vx) * 17 * frames; spin = s.turn; }
            else if (!it.grounded && !it.chute) { s.turn -= Mathf.Sign((float)it.vx + 0.001f) * 7 * frames; spin = s.turn; }
            else s.turn = 0;
            float sway = it.chute ? Mathf.Sin(s.born * 0.055f + it.uid) * 9 : 0;
            var rot = Quaternion.Euler(0, 0, spin + sway);
            s.model.localRotation = rot * Quaternion.Euler(0, it.grounded ? Mathf.Sin(s.born * 0.035f) * 16 : 0, 0);
            s.model.localPosition = new Vector3(x, y + half, 0) - s.model.localRotation * new Vector3(0, half, 0);
            s.model.localScale = Vector3.one * (it.grounded ? 1 + 0.035f * Mathf.Sin(s.born * 0.11f) : 1);
            // the last three seconds: it flickers, faster and faster
            float left = it.life;
            Show(s, it.flying || left > 180 || Mathf.Repeat(left, left > 70 ? 14 : 8) > (left > 70 ? 4 : 3));

            if (it.chute || s.chute != null)
            {
                s.chute ??= ItemPart(set, s.go.transform, "Chute");
                s.open = it.chute ? Mathf.Min(1, s.born / 14) : s.open - frames / 16;
                if (s.open <= 0) { UnityEngine.Object.Destroy(s.chute.gameObject); s.chute = null; }
                else
                {
                    if (it.chute) s.at = new Vector3(x, y + half, 0) + rot * new Vector3(0, half - 1, 0);
                    else s.at += new Vector3(0.35f, 0.3f, 0) * frames; // (let go: away on the wind, folding up)
                    s.chute.localPosition = s.at;
                    s.chute.localRotation = Quaternion.Euler(0, s.born * 0.6f, 0) * rot;
                    s.chute.localScale = new Vector3(s.open, 0.4f + 0.6f * s.open, s.open);
                }
            }

            if (it.grounded && s.puff > (it.kind == 5 ? 9 : 34)) // a glint now and then: there's something here
            {
                s.puff = 0;
                Sparks(x + UnityEngine.Random.Range(-4f, 4f), y + UnityEngine.Random.Range(0.4f, 1f) * look.tall, look.main, 2, 0.5f, 24);
            }
            else if (it.flying && s.puff > 1.5f)
            {
                s.puff = 0;
                Sparks(x, y + half, look.main, 2, 0.7f, 14);
            }
        }

        static void Show(ItemSeen s, bool on) { if (s.model.gameObject.activeSelf != on) s.model.gameObject.SetActive(on); }

        // TURBO BOOTS: fire off the heels of whoever wears them, for as long as they last.
        void Rushing(SimWorld w, float frames)
        {
            foreach (var f in w.fighters)
            {
                if (f.rush <= 0 || !f.IsActive) continue;
                rushPuff.TryGetValue(f.port, out float p);
                rushPuff[f.port] = p += frames;
                float speed = Mathf.Abs((float)f.vx);
                if (p < (speed > 0.8f ? 1.6f : 7)) continue;
                rushPuff[f.port] = 0;
                float x = (float)f.x, y = (float)f.y, back = speed > 0.3f ? Mathf.Sign((float)f.vx) : f.facing;
                Spray(x - back * 3, y + 1.5f, back > 0 ? 165 : 15, 40, speed > 0.8f ? 4 : 2, 1.2f + speed, p % 2 < 1 ? ItemGold : ItemRed, 14, 1.1f, -0.02f);
            }
        }

        // One-shots; true if the event is one of these.
        bool ItemEvent(SimWorld w, SimEvent e)
        {
            if (!ItemLooks.TryGetValue(e.id ?? "", out var look)) return false;
            float x = (float)e.x, y = (float)e.y;
            var who = e.port >= 0 && e.port < w.fighters.Count ? w.fighters[e.port] : null;
            float tall = who != null ? (float)GameData.Character(who).height : 20;
            switch (e.type)
            {
                case "itemFall": Smoke(x, y + 6, 4); Sparks(x, y + 6, look.main, 8, 1.4f, 20); return true;
                case "itemDown": Dust(x, y, 5, 5); return true;
                case "itemLand": Dust(x, y, 6, 6); Sparks(x, y + 2, look.main, 7, 1.8f, 14); return true;
                case "itemFade": Smoke(x, y, 4); return true;
                case "itemTake": Ring(x, y + look.tall / 2, look.main, 11, 12); return true;
                case "itemThrown": Smoke(x, y + 4, 3); return true;
                case "itemGet":
                {
                    float px = who != null ? (float)who.x : x, py = who != null ? (float)who.y : y;
                    bool big = e.id == "bolt";
                    Flash(px, py + tall / 2, look.main, big ? 40 : 24, big ? 16 : 11, big ? 0.8f : 0.55f);
                    ShockRing(px, py + 1, big ? 34 : 20, 16, look.main, true);
                    Sparks(px, py + tall / 2, look.main, big ? 26 : 14, big ? 3f : 2f, 26);
                    Sparks(px, py + tall / 2, Color.white, 6, 1.4f, 18);
                    if (big) shakeRequest = Mathf.Max(shakeRequest, 2.4f);
                    string word = e.id == "snack" ? "-" + (int)StageItems.Heal + "%" : big ? "FULL METER" : e.id == "cell" ? "+1 BAR" : look.word;
                    if (word != null) CheatCode(px, py + tall + 13, word, Color.Lerp(look.main, Color.white, 0.35f), 55, 0.8f);
                    return true;
                }
                case "itemHit":
                {
                    if (e.id == "boom") return true; // (its own burst says it)
                    float side = Mathf.Cos((float)e.angle * Mathf.Deg2Rad), up = Mathf.Sin((float)e.angle * Mathf.Deg2Rad), p = Mathf.Clamp01((float)e.kb / 130f);
                    Flash(x, y, Color.white, 14 + 9 * p, 8);
                    Sheet(p > 0.45f ? "hit-spark-heavy" : "hit-spark-medium", x, y, 28 + 14 * p, Color.white);
                    ShockRing(x, y, 12 + 8 * p, 11, look.main, false);
                    BurstSparks(x, y, look.main, 14, 3.2f + 2 * p, new Vector2(side, up), 0.7f, 20, 1.2f);
                    shakeRequest = Mathf.Max(shakeRequest, 1.8f + 2.5f * p);
                    return true;
                }
                case "itemBits":
                    Smoke(x, y, 6);
                    Debris(x, y, lowFx ? 5 : 11, 1.0f, 2.0f);
                    Sparks(x, y, look.main, 16, 2.6f, 22);
                    return true;
                case "itemBoom":
                {
                    float r = (float)e.r;
                    Flash(x, y, new Color(1f, 0.92f, 0.70f), r * 2.3f, 14, 0.95f);
                    Sheet("hit-spark-heavy", x, y, r * 2.2f, Color.white);
                    var beat = new[] { ItemGold, new Color(1f, 0.38f, 0.30f), ItemCyan };
                    for (int k = 0; k < (lowFx ? 1 : 3); k++) // its last three beats
                    {
                        var c = beat[k];
                        float size = r * (1.9f - 0.35f * k);
                        Later(k * 6 + 0.01f, () => ShockRing(x, y, size, 15, c * 0.55f, false));
                    }
                    Spray(x, y, 90, 360, lowFx ? 12 : 26, 4.2f, ItemGold, 34, 1.6f, 0.07f);
                    Spray(x, y, 90, 360, lowFx ? 6 : 14, 3.0f, ItemRed, 30, 1.5f, 0.07f);
                    Debris(x, y, lowFx ? 6 : 14, 1.2f, 2.8f);
                    for (int k = 0; k < 2; k++) Smoke(x + (k - 0.5f) * r * 0.7f, y - 2, 7);
                    shakeRequest = Mathf.Max(shakeRequest, 5.2f);
                    return true;
                }
            }
            return false;
        }

        void ClearItems()
        {
            foreach (var s in itemSeen.Values) UnityEngine.Object.Destroy(s.go);
            itemSeen.Clear();
            rushPuff.Clear();
        }
    }
}
