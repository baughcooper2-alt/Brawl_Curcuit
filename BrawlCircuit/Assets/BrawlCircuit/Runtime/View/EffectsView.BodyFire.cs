// =============================================================================
// EffectsView.BodyFire.cs - fire that always burns on a fighter's body (models.json profile "bodyFire": Heatblast's hands and
// the crown of his head): every few ticks, at each spot's bone, a tongue of flame licks up (hot gold at the core, orange to red
// at the edges, the same flames the burning hits leave), with embers floating off now and then; a bigger lick when he moves
// fast. Drawn just in front of the bone so it sits on the model as he moves. Stops while he's KO'd. Presentation only.
// (His flame hair itself is the model's "fire_" material drawn by Fire.shader: FighterView.FireParts.)
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        void UpdateBodyFire(SimWorld w)
        {
            if (bonePos == null) return;
            foreach (var f in w.fighters)
            {
                if (!f.IsActive) continue;
                var def = GameData.Character(f.charId);
                if (!ModelLibrary.Profiles.TryGetValue(def.modelProfile ?? f.charId, out var prof) || prof.bodyFire.Count == 0) continue;
                float body = (float)def.height;
                float speed = Mathf.Min(1, (float)System.Math.Sqrt(f.vx * f.vx + f.vy * f.vy) / 4f);
                for (int i = 0; i < prof.bodyFire.Count; i++)
                {
                    var spot = prof.bodyFire[i];
                    int every = Mathf.Max(1, spot.every) * (lowFx ? 2 : 1);
                    if ((w.frame + f.port * 3 + i) % every != 0) continue;
                    var at = bonePos(f.port, spot.bone);
                    if (!at.HasValue) continue;
                    var p = at.Value;
                    float x = p.x + Random.Range(-1f, 1f) * spot.spread * body;
                    float y = p.y + spot.lift * body + Random.Range(-0.5f, 1f) * spot.spread * body;
                    float s = body * spot.size * Random.Range(0.75f, 1.2f) * (1 + 0.35f * speed);
                    // flames rise, leaning back from the way he's moving
                    float lean = Mathf.Clamp(-(float)f.vx * 0.06f, -0.5f, 0.5f);
                    var c = Color.Lerp(FlameRed, FlameGold, Random.Range(0.35f, 1f));
                    var drift = new Vector2((float)f.vx * 0.5f + Random.Range(-0.06f, 0.06f), 0.32f * body / 50f);
                    FlameTongue(x, y, Mathf.PI / 2 + lean + Random.Range(-0.3f, 0.3f), s, c, Random.Range(8f, 12f), drift, p.z - 1.5f);
                    if (Random.value < 0.4f) FlameTongue(x, y, Mathf.PI / 2 + lean, s * 0.55f, FireHot, Random.Range(6f, 9f), drift, p.z - 1.6f); // the white-hot core
                    if (Random.value < 0.12f) Embers(x, y + s * 0.5f, new Vector2((float)f.vx * 0.3f, 0.45f), 1, body * 0.012f);
                }
            }
        }
    }
}
