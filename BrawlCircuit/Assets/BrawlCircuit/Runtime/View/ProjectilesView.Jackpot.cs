// =============================================================================
// ProjectilesView.Jackpot.cs - what Jackpot throws: cards with the suit he was dealt, two dice that come to rest showing what they
// rolled, the big die, the bin lid on its way round, the wind off his umbrella. Models: tools/fighters/jackpot/props.py.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class ProjectilesView
    {
        static readonly string[] JkSuit = { "spade", "heart", "club", "diamond" };
        // Which way each number of the die faces (the model's x comes in mirrored).
        static readonly Vector3[] JkFace = { Vector3.up, Vector3.left, Vector3.up, Vector3.forward, Vector3.back, Vector3.down, Vector3.right };
        static readonly Color JkGold = new Color(1f, 0.80f, 0.25f, 0.6f), JkPlum = new Color(0.62f, 0.25f, 0.85f, 0.6f);

        static bool JackpotShot(string visual) => visual != null && visual.StartsWith("jackpot_");

        void CreateJackpot(Entry e, Projectile p, ProjectileDef pd)
        {
            e.model = new GameObject("model").transform;
            e.model.SetParent(e.go.transform, false);
            string prop = null;
            float size = 1;
            switch (e.visual)
            {
                case "jackpot_card": case "jackpot_deckcard": // (the size a card is in his hand: easy to follow, easy to tell apart)
                    prop = JkSuit[(p.shot < 0 ? p.uid : p.shot / 13) % 4];
                    size = e.visual == "jackpot_card" ? 5.4f + (p.shot >= 0 ? 1.6f * (p.shot % 13) / 12f : 0) : 4.0f;
                    break;
                case "jackpot_joker": prop = "joker"; size = 7.6f; break;
                case "jackpot_die": prop = "die"; size = 4.0f; break;
                case "jackpot_bigdie": prop = "die"; size = 15f; break;
                case "jackpot_lid": prop = "lid"; size = e.r * 2; break;
            }
            if (prop == null) return;
            var asset = ModelLibrary.Get("assets/models/props/jackpot_" + prop + ".glb");
            if (asset != null)
            {
                var m = asset.Instantiate(e.model);
                m.transform.localScale = Vector3.one * size;
            }
            if (e.visual == "jackpot_card" || e.visual == "jackpot_joker" || e.visual == "jackpot_deckcard")
            {
                var c = e.visual == "jackpot_joker" ? JkPlum : JkGold;
                AddTrail(e.go, c, A(c, 0), e.visual == "jackpot_deckcard" ? 0.10f : 0.16f, size * 0.55f, 0, true);
            }
            else if (e.visual == "jackpot_lid") AddTrail(e.go, new Color(0.85f, 0.92f, 1f, 0.45f), new Color(0.7f, 0.8f, 1f, 0), 0.13f, size * 0.6f, 0, true);
        }

        // True: this shot is one of his, placed.
        bool UpdateJackpot(Entry e, Projectile p, ProjectileDef pd, float x, float y, Vector2 vel, float alpha)
        {
            if (!JackpotShot(e.visual)) return false;
            float age = p.age + alpha, grow = Mathf.Clamp01((age + 2) / 4f);
            var go = e.go.transform;
            switch (e.visual)
            {
                case "jackpot_die":
                {
                    int n = Mathf.Clamp(p.shot, 1, 6);
                    float rest = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(30, 46, age)), t = Mathf.Max(0, age - 48);
                    bool bad = p.offer <= 5, big = p.offer >= 9;
                    float shake = t > 0 && (bad || big) ? Mathf.Sin(t * 2.4f) * Mathf.Min(1, t / 12f) * 0.35f : 0;
                    go.localPosition = new Vector3(x + shake, y + Mathf.Lerp(0, 0.2f, rest), -1.5f);
                    var lie = Quaternion.Euler(-24, 28, 0) * Quaternion.FromToRotation(JkFace[n], Vector3.back);
                    var tumble = Quaternion.Euler(age * 23, age * 9 + p.uid * 40, -age * 19 * p.facing);
                    e.model.localRotation = Quaternion.Slerp(tumble, lie, rest);
                    e.model.localScale = Vector3.one * grow * (1 + (t > 0 ? 0.25f * Mathf.Min(1, t / 14f) : 0));
                    break;
                }
                case "jackpot_bigdie":
                    go.localPosition = new Vector3(x, y, -2);
                    e.model.localRotation = Quaternion.Euler(-24 + age * 2, 28 + age * 6, 0) * Quaternion.FromToRotation(JkFace[Mathf.Clamp(p.shot, 1, 6)], Vector3.back);
                    e.model.localScale = Vector3.one * (age < 5 ? 0.4f + 0.75f * age / 5f : age < 9 ? 1.15f - 0.15f * (age - 5) / 4f : Mathf.Clamp01((34 - age) / 8f));
                    break;
                case "jackpot_lid": // flat like a plate, tipped to the camera; on its edge along the floor
                    go.localPosition = new Vector3(x, y, -1.5f);
                    e.model.localRotation = p.id == "lidRoll" ? Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, age * 24 * p.facing, 0) : Quaternion.Euler(-26, 0, 9 * p.facing) * Quaternion.Euler(0, age * 34, 0);
                    e.model.localScale = Vector3.one * grow;
                    break;
                case "jackpot_gust":
                    go.localPosition = new Vector3(x, y, -1.5f);
                    if (p.age != e.lastAge) { e.lastAge = p.age; if (p.age % 3 == 0) effects.JkBreeze(x, y, vel, e.r); }
                    break;
                default: // a card: face to the camera, turning over as it goes
                {
                    go.localPosition = new Vector3(x, y, -1.5f);
                    float a = vel.sqrMagnitude > 1e-4f ? Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg : 0;
                    e.model.localRotation = Quaternion.Euler(0, 0, a - 90) * Quaternion.Euler(0, 32 * Mathf.Sin(age * 0.45f + p.uid), 0) * Quaternion.Euler(0, 0, e.visual == "jackpot_card" ? age * -7 * p.facing : 0);
                    e.model.localScale = Vector3.one * grow;
                    break;
                }
            }
            return true;
        }
    }
}
