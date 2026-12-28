// =============================================================================
// EffectsView.Cairn.cs - Cairn's crystal and his weight, drawn from the sim's events and state (Sim/Engine/Cairn.cs):
//   * blue, turquoise and green crystal: chips off him when he's hit, a spray of it from every blow that spends some, spikes out of
//     the floor ahead of Bedrock Slam and round his down smash (as many as he paid for)
//   * the burst out of his back that throws him up, his plating going on and coming off, the crystal bursting out of him and the
//     volleys of his Circuit Breaker, a shard shedding pieces where it bounces and going to bits
//   * dust, cracks and a shake for the size of him
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly Color CrnBlue = new Color(0.10f, 0.42f, 1f), CrnTeal = new Color(0.08f, 0.84f, 0.88f), CrnGreen = new Color(0.24f, 1f, 0.58f), CrnPale = new Color(0.80f, 1f, 0.96f);
        static readonly Color[] CrnTints = { CrnTeal, CrnBlue, CrnGreen };

        readonly Dictionary<int, BriSeen> crnSeen = new Dictionary<int, BriSeen>();

        void CrystalBits(float x, float y, int n, Vector2 dir, float spread, float speed, float size, float life = 28) => IceShards(x, y, n, dir, spread, speed, size, life, CrnTints);

        // One-shots; true if the event is fully handled here.
        bool CairnEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, fx = x + (float)e.dx, fy = y + (float)e.dy, v = Mathf.Max(0.4f, (float)e.r), h = HeightOf(e.port), k = (float)e.level;
            switch (e.type)
            {
                case "crnDust": Stomp(fx, fy, v); return true;
                case "crnSlam": // flat on his shell
                {
                    Stomp(fx, fy, 1.7f * v);
                    float paid = PaidShare(e.port);
                    if (paid <= 0) return true;
                    CrystalBits(fx, fy + 3, 10 + (int)(20 * paid), Vector2.up, 1.5f, 2.6f, 3.4f, 32);
                    for (int i = 0; i < 6; i++)
                    {
                        float out1 = (9.5f + 4.2f * (i / 2)) * (i % 2 == 0 ? 1 : -1);
                        if (i / 2 < Mathf.CeilToInt(paid * 3)) CrystalSpike(fx + out1, fy, 10 - 2.2f * (i / 2), out1 * 2.2f, i / 2 * 1.5f, 20);
                    }
                    return true;
                }
                case "crnQuake": // his fists: the floor breaks along in front of him
                {
                    var me = FxFighter(e.port);
                    if (me == null) return true;
                    bool drop = me.move == GameData.Character(me).Move("dspecialAir")?.landMove;
                    float paid = PaidShare(e.port), at = drop ? 14 : 21;
                    Stomp(fx - me.facing * 5, fy, 1.5f * v);
                    for (int i = 0; i < (drop ? 2 : 3); i++)
                    {
                        if (i > 0 && paid < i * 0.5f - 0.01f) break;
                        float px = x + me.facing * (at + i * (drop ? 9 : 8)), wait = 1 + i * 4;
                        Later(wait, () => { FloorCrack(px, fy, 5); Debris(px, fy, 4, 1.0f, 1.3f); shakeRequest = Mathf.Max(shakeRequest, 2); });
                        for (int j = -1; j <= 1; j++) CrystalSpike(px + j * 2.6f, fy, (j == 0 ? 12 : 7.5f) * (1 - 0.1f * i), me.facing * 9 + j * 13, wait + Mathf.Abs(j), 18);
                    }
                    return true;
                }
                case "crnChips": CrystalBits(fx, fy, Mathf.RoundToInt(9 * v), Vector2.up, 1.2f, 1.8f * v + 0.4f, 2.0f, 24); return true;
                case "crnFlick": // off his claw and away
                    CrystalBits(fx, fy, 1, new Vector2(Mathf.Sign((float)e.dx), 0.25f), 0.02f, 4.2f, 2.4f, 34);
                    StarBurst(fx, fy, CrnPale, 4, 9);
                    return true;
                case "crnGrow": // more of it tears out of his back
                    StarBurst(fx, fy, CrnPale, 15 * v, 9);
                    Flash(fx, fy, CrnTeal, 26 * v, 12, 0.6f);
                    CrystalBits(fx, fy, Mathf.RoundToInt(14 * v), Vector2.up, 1.3f, 2.4f, 2.6f, 30);
                    ShockRing(fx, y + 0.4f, 24 * v, 14, CrnTeal, true);
                    shakeRequest = Mathf.Max(shakeRequest, 2.6f * v);
                    return true;

                case "crystalLost": // knocked off him
                    CrystalBits(x, y, 3 + Mathf.RoundToInt((float)e.dmg * 0.5f), Vector2.up, 1.4f, 1.7f, 1.7f, 26);
                    return true;
                case "crystalFull": // as tall as they get
                {
                    var at = bonePos?.Invoke(e.port, "crystal_main") ?? new Vector3(x, y, 0);
                    StarBurst(at.x, at.y + 2, CrnPale, 6, 14);
                    return true;
                }
                case "crystalSpent": Spent(e, x, y, h, k); return true;
                case "crystalHit": // breaking on them
                    CrystalBits(x, y, 5 + (int)(17 * k * (e.id == "fsmash" ? 1 : 0.5f)), new Vector2(e.dir, 0.45f).normalized, 0.75f, 2.2f + 1.6f * k, 2.0f + 1.6f * k, 30);
                    StarBurst(x, y, CrnGreen, 7 + 9 * k, 9);
                    Flash(x, y, CrnTeal, 9 + 12 * k, 9, 0.6f);
                    return true;

                case "armor" when FxFighter(e.port) is Fighter hit && GameData.Character(hit)?.cairn != null: // shrugged off: it chips his shell
                    CrystalBits(x, y + 3, 4, Vector2.up, 1.3f, 1.5f, 1.5f, 20);
                    StarBurst(x, y + 3, CrnPale, 6, 8);
                    return true;

                case "platingOn":
                    ShockRing(x, y, h * 1.3f, 16, CrnTeal, false);
                    Flash(x, y, CrnTeal, h * 1.1f, 14, 0.55f);
                    StarBurst(x, y, CrnPale, h * 0.7f, 10);
                    CrystalBits(x, y, 16, Vector2.up, Mathf.PI, 2.2f, 2.2f, 26);
                    shakeRequest = Mathf.Max(shakeRequest, 2.4f);
                    return true;
                case "platingOff": CrystalBits(x, y, 14, Vector2.up, 1.5f, 1.4f, 1.9f, 28); return true;

                case "barrage": // out of his back
                {
                    var d = new Vector2((float)e.dx, (float)e.dy);
                    float mx = x + d.x * 13, my = y + d.y * 13;
                    Flash(mx, my, CrnTeal, 17, 7, 0.75f);
                    StarBurst(mx, my, CrnPale, 11, 7);
                    ShockCones(mx, my, d, h * 0.55f, 0.7f, CrnTeal);
                    CrystalBits(mx, my, 5, d, 0.5f, 3.2f, 1.7f, 18);
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    return true;
                }
                case "bounce" when e.id == "shard": // some of it stays there
                    CrystalBits(x, y + 1, 9, new Vector2(Mathf.Sign((float)e.dx) * 0.4f, 1).normalized, 0.9f, 2.1f, 2.3f, 28);
                    Dust(x, y, 4, 5);
                    return true;
            }
            return false;
        }

        float PaidShare(int port)
        {
            var f = FxFighter(port);
            return f != null && f.crystalInst == f.moveInstance ? (float)f.crystalShare : 0;
        }

        // Crystal used up by a move that spends it whether or not it hits.
        void Spent(SimEvent e, float x, float y, float h, float k)
        {
            var back = bonePos?.Invoke(e.port, "crystal_main") ?? new Vector3(x, y, 0);
            if (e.id == "uspecial") // the split in his shell goes off under him
            {
                Flash(back.x, back.y, CrnTeal, 16 + 12 * k, 10, 0.75f);
                StarBurst(back.x, back.y, CrnPale, 8 + 5 * k, 8);
                ShockRing(back.x, back.y, 10 + 8 * k, 11, CrnTeal, false);
                CrystalBits(back.x, back.y, 8 + (int)(18 * k), Vector2.down, 0.8f, 2.4f + 1.4f * k, 2.8f, 30);
                shakeRequest = Mathf.Max(shakeRequest, 1.5f + 2 * k);
            }
            else if (e.id == "sspecial") CrystalBits(back.x, back.y, 4 + (int)(8 * k), Vector2.up, 1.1f, 1.8f, 2.0f, 24);
        }

        // Something as heavy as he is, coming down.
        void Stomp(float x, float y, float v)
        {
            ShockRing(x, y, 16 * v, 13, new Color(1, 0.96f, 0.90f), true);
            FloorCrack(x, y, 6 * v);
            Debris(x, y, Mathf.RoundToInt(6 * v), 0.8f * v, 1.1f * v);
            DirDust(x + 2, y, 1, 7, 2.2f * v, 0.7f * v);
            DirDust(x - 2, y, -1, 7, 2.2f * v, 0.7f * v);
            shakeRequest = Mathf.Max(shakeRequest, 2.2f * v);
        }

        // Crystal up through the floor `wait` frames from now: `tall`, leaning `lean` degrees off straight up (+: to the right); it breaks up as it goes.
        void CrystalSpike(float x, float y, float tall, float lean, float wait, float life)
        {
            int n = Random.Range(0, CrnTints.Length);
            float z = Random.Range(-3f, 1f), wide = tall * Random.Range(0.30f, 0.38f), turn = Random.Range(0f, 360f);
            Later(wait, () =>
            {
                MeshFx(ElementMeshes.Crystal(), new Color(CrnTints[n].r, CrnTints[n].g, CrnTints[n].b, 0.95f), false, life, (fx, t) =>
                {
                    float up = t < 0.16f ? Mathf.Sin(t / 0.16f * Mathf.PI * 0.5f) * 1.08f : t < 0.75f ? 1 : 1 - (t - 0.75f) / 0.25f;
                    var way = Quaternion.Euler(0, 0, -Mathf.Clamp(lean, -48, 48));
                    fx.go.transform.localPosition = new Vector3(x, y, z) + way * new Vector3(0, tall * 0.46f * (2 * up - 1), 0);
                    fx.go.transform.localRotation = way * Quaternion.Euler(0, turn, 0);
                    fx.go.transform.localScale = new Vector3(wide, tall, wide) * Mathf.Max(0.05f, Mathf.Min(1, up + 0.2f));
                }, ice: true);
                CrystalBits(x, y + 1, 2, Vector2.up, 0.7f, 1.7f, 1.4f, 22);
            });
            Later(wait + life * 0.75f, () => CrystalBits(x, y + tall * 0.4f, 2, Vector2.up, 1.2f, 1.0f, 1.5f, 20));
        }

        // A shard of his going to bits.
        public void CrystalBreak(float x, float y, float r)
        {
            CrystalBits(x, y, 5 + Mathf.RoundToInt(r * 1.6f), Vector2.up, Mathf.PI, 1.4f + 0.16f * r, 1.2f + 0.36f * r, 28);
            StarBurst(x, y, CrnPale, r * 1.7f, 8);
            Flash(x, y, CrnTeal, r * 2.4f, 9, 0.5f);
        }

        void CairnLoops(SimWorld w)
        {
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f);
                if (def?.cairn == null) continue;
                if (!crnSeen.TryGetValue(f.port, out var s)) crnSeen[f.port] = s = new BriSeen { x = (float)f.x };
                Weight(f, s, (float)def.height);
                if (!f.IsActive || f.hitlag > 0 || w.frame % 3 != 0) continue;
                if (f.state == FState.SPECIAL && f.move == "uspecial" && f.vy > 0.6 && PaidShare(f.port) > 0) // it goes on breaking off him on the way up
                    CrystalBits((float)f.x, (float)f.y + 6, 2, Vector2.down, 0.5f, 1.4f, 2.0f, 22);
                if (f.plating > 0 && w.frame % 12 == 0)
                    StarBurst((float)f.x + Random.Range(-6f, 6f), (float)f.y + Random.Range(5f, 19f), CrnPale, 3.2f, 11);
            }
        }
    }
}
