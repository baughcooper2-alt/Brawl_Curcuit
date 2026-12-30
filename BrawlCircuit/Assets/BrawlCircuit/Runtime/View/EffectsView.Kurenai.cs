// =============================================================================
// EffectsView.Kurenai.cs - what comes off Kurenai's sword and tails, drawn from the sim's events and state (Sim/Engine/Kurenai.cs):
//   * red crescents edged in white, and petals: the only two shapes she has, big or small as the blow is
//   * her copies' comings and goings (the copies themselves: FighterView.Kurenai.cs, ProjectilesView.Kurenai.cs)
//   * the spirit fire: small red flames at the ends of her tails, a glow down the blade, the second cut a moment after the first
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly Color KrRed = new Color(1f, 0.15f, 0.23f), KrPale = new Color(1f, 0.93f, 0.90f), KrDeep = new Color(0.34f, 0.01f, 0.06f), KrRose = new Color(1f, 0.52f, 0.54f);
        static readonly string[] KrTips = { "tail.05", "cloth_tail_up_l.05", "cloth_tail_up_r.05", "cloth_tail_mid_l.05", "cloth_tail_mid_r.05", "cloth_tail_low_l.05", "cloth_tail_low_r.05" };
        static Mesh krPetal;

        // One petal: a small cupped leaf, notched at its end, paler at the root.
        static Mesh KrPetal()
        {
            if (krPetal != null) return krPetal;
            var v = new Vector3[11];
            var c = new Color[11];
            var t = new int[27];
            v[0] = new Vector3(0, -0.5f, 0);
            c[0] = new Color(1f, 0.86f, 0.84f);
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.Lerp(-150, 150, i / 9f) * Mathf.Deg2Rad, r = 0.30f * (1 - 0.0f * i);
                float notch = i == 4 || i == 5 ? -0.05f : 0;
                v[i + 1] = new Vector3(Mathf.Sin(a) * r, 0.06f + Mathf.Cos(a) * (0.40f + notch), 0.16f * Mathf.Abs(Mathf.Sin(a)));
                c[i + 1] = Color.Lerp(new Color(1f, 0.70f, 0.70f), KrRed, Mathf.Clamp01(0.3f + v[i + 1].y * 1.8f));
            }
            for (int i = 0; i < 9; i++) { t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = i + 2; }
            krPetal = new Mesh { name = "kurenai petal", vertices = v, colors = c, triangles = t };
            krPetal.RecalculateNormals();
            krPetal.RecalculateBounds();
            return krPetal;
        }

        // Petals thrown out of (x, y) round `dir`: quick at first, then they hang and rock down.
        void Petals(float x, float y, int n, Vector2 dir, float spread, float speed, float size, float life = 46, float reach = 0)
        {
            if (lowFx) n = (n + 2) / 3;
            float a0 = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < n; i++)
            {
                float a = a0 + Random.Range(-spread, spread), sp = speed * Random.Range(0.35f, 1.1f), lf = life * Random.Range(0.7f, 1.2f), big = size * Random.Range(0.7f, 1.2f), rock = Random.Range(0f, 6.28f);
                var v = new Vector3(Mathf.Cos(a), Mathf.Sin(a), Random.Range(-0.15f, 0.15f)) * sp;
                var p0 = new Vector3(x, y, -2.6f + Random.Range(-1.5f, 1.5f)) + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * reach;
                var turn = Quaternion.Euler(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
                var spin = new Vector3(Random.Range(-7f, 7f), Random.Range(-7f, 7f), Random.Range(-5f, 5f));
                MeshFx(KrPetal(), Color.white, false, lf, (fx, t) =>
                {
                    float f = t * lf, gone = (1 - Mathf.Exp(-0.10f * f)) / 0.10f;
                    fx.go.transform.localPosition = p0 + v * gone + new Vector3(Mathf.Sin(f * 0.13f + rock) * 1.1f * t, -0.11f * f * t, 0);
                    fx.go.transform.localRotation = turn * Quaternion.Euler(spin * f);
                    fx.go.transform.localScale = Vector3.one * big * (t < 0.7f ? Mathf.Min(1, 0.4f + f * 0.3f) : Mathf.Max(0.02f, 1 - (t - 0.7f) / 0.3f));
                }, vertexColors: true);
            }
        }

        // A crescent off her blade, red round white.
        void KrArc(float x, float y, float deg, int half, float from, float to, float life, float slide = 0, float wait = 0, float spin = 0, bool flat = false, float thick = 0.2f, float rise = 0) =>
            WhiteArc(x, y, deg, half, thick, from, to, life, slide, wait, spin, flat, rise, own: AnimeLooks["kurenai"]);

        // A tongue of her red fire, `deg` the way it points (90 up).
        void KrFlame(float x, float y, float deg, float size, float life, float from = 0, float fly = 0, float z = -1.5f) =>
            CelShard(Shp.Flame, x, y, deg, from, fly, size, 0.85f, KrRed, KrRose, KrPale, life, z);

        // A thin ring of light round (x, y), growing.
        void KrRing(float x, float y, float size, float life) => KrArc(x, y, 0, 180, size * 0.25f, size * 0.5f, life, 0, 0, 40, false, 0.1f);

        // Her appearing, or going: a puff of red smoke's edge and petals.
        void KrPuff(float x, float y, float h, int petals)
        {
            KrRing(x, y, h * 0.9f, 10);
            Flash(x, y, KrRose, h * 0.55f, 8, 0.45f);
            Petals(x, y, petals, Vector2.up, Mathf.PI, 1.5f, 2.0f, 44, h * 0.2f);
        }

        // One-shots; true if the event is fully handled here.
        bool KurenaiEvent(SimWorld w, SimEvent e)
        {
            if (e.type == "counterReady" && FxFighter(e.port) is Fighter still && GameData.Character(still)?.kurenai != null) return true; // (her own: kurStance)
            if (e.type == null || !e.type.StartsWith("kur")) return false;
            float x = (float)e.x, y = (float)e.y, fx = x + (float)e.dx, fy = y + (float)e.dy, v = Mathf.Max(0.4f, (float)e.r), h = HeightOf(e.port), way = FxFighter(e.port)?.facing ?? 1;
            float ahead = way > 0 ? 0 : 180;
            bool floor = FxFighter(e.port)?.grounded ?? true; // (rings, cracks and dust need a floor under her)
            switch (e.type)
            {
                case "kurPhaseOut":
                    Flash((float)e.x, (float)e.y, KrPale, 26, 8, 0.8f);
                    KrRing((float)e.x, (float)e.y, 34, 13);
                    Petals((float)e.x, (float)e.y, 16, Vector2.up, 3.1f, 1.9f, 1.8f);
                    return true;
                // --- her moves' own (tools/fighters/kurenai/moves.py) ---
                case "kurDash":
                    if (floor) DirDust(x, y + 0.5f, -way, 6, 2.6f, 0.9f);
                    Petals(fx, fy, 5, new Vector2(-way, 0.3f).normalized, 0.5f, 1.6f, 1.8f, 34);
                    return true;
                case "kurCrescent":
                    KrArc(fx - way * 5, fy, ahead, 66, 11 * v, 16 * v, 13, 5, 0, way * -50);
                    Petals(fx, fy, (int)(5 * v), new Vector2(way, 0.25f).normalized, 0.7f, 1.9f, 1.9f, 36);
                    return true;
                case "kurCrescentUp":
                    KrArc(fx, fy - 6, 90, 74, 12 * v, 18 * v, 14, 4, 0, way * 60);
                    Petals(fx, fy, (int)(6 * v), Vector2.up, 0.8f, 2.0f, 1.9f, 40);
                    return true;
                case "kurCrescentLow":
                    KrArc(fx, y + 1.0f, ahead, 80, 11 * v, 17 * v, 12, 5, 0, way * -60, true);
                    if (floor) DirDust(fx, y + 0.5f, way, 5, 2.2f, 0.8f);
                    return true;
                case "kurTailsUp": // the seven of them, up through the ground ahead
                    for (int i = 0; i < 5; i++) { int k = i; Later(i * 0.6f, () => { float px = fx + (k - 2) * 3.2f * v; Column(px, y, (15 - 2.2f * Mathf.Abs(k - 2)) * v, 1.9f, k % 2 == 0 ? KrRed : KrPale, 13, (k - 2) * 4); }); }
                    if (floor) Dust(fx, y, 6, 6);
                    Petals(fx, y + 5, 8, Vector2.up, 0.6f, 2.6f, 2.0f, 44);
                    shakeRequest = Mathf.Max(shakeRequest, 1.8f * v);
                    return true;
                case "kurTailBurst":
                    for (int i = 0; i < 7; i++) { float a = 180f * i / 6; KrFlame(fx, fy, a, 11 * v, 13, 4 * v, 6 * v, -2.6f); } // (one for each tail)
                    if (floor) ShockRing(fx, y + 0.5f, 34 * v, 13, KrRed, true);
                    Petals(fx, fy, 12, Vector2.up, 1.6f, 2.6f, 2.0f, 44, 5);
                    if (floor) DirDust(fx + 5, y + 0.5f, 1, 6, 2.5f, 0.9f);
                    if (floor) DirDust(fx - 5, y + 0.5f, -1, 6, 2.5f, 0.9f);
                    shakeRequest = Mathf.Max(shakeRequest, 2.2f * v);
                    return true;
                case "kurSlam":
                    if (floor) ShockRing(fx, y + 0.4f, 28 * v, 13, KrRed, true);
                    if (floor) FloorCrack(fx, y, 7 * v);
                    if (floor) Debris(fx, y, 5, 0.9f, 1.2f);
                    if (floor) Dust(fx, y, 7, 6);
                    Petals(fx, y + 2, 8, Vector2.up, 1.1f, 2.2f, 2.0f, 40);
                    shakeRequest = Mathf.Max(shakeRequest, 2.6f * v);
                    return true;
                case "kurRelease":
                    KrArc(x + way * 5, fy, ahead, 72, 12 * v, 19 * v, 14, 8, 0, way * -70);
                    Flash(fx, fy, KrRed, 20 * v, 8, 0.7f);
                    Petals(fx, fy, 7, new Vector2(way, 0.1f).normalized, 0.8f, 2.4f, 2.0f, 36);
                    shakeRequest = Mathf.Max(shakeRequest, 1.4f * v);
                    return true;
                case "kurSpiral": // a rope of red round her as she goes up
                    for (int i = 0; i < 7; i++)
                    {
                        int k = i;
                        Later(k * 2, () =>
                        {
                            var f = FxFighter(e.port);
                            if (f == null || f.state != FState.SPECIAL) return;
                            KrArc((float)f.x, (float)f.y + h * 0.35f, k * 130, 84, 10, 13, 13, 0, 0, way * 200, true, 0.2f, 4);
                            Petals((float)f.x, (float)f.y + 3, 3, Vector2.down, 1.1f, 1.2f, 1.9f, 40, 4);
                        });
                    }
                    if (floor) Dust(x, y, 6, 6);
                    if (floor) ShockRing(x, y + 0.4f, 26, 12, KrRed, true);
                    return true;
                case "kurStance":
                    if (bonePos?.Invoke(e.port, "sword") is Vector3 hilt) Twinkle(hilt.x, hilt.y, 9, KrPale, 14);
                    KrRing(x, y + h * 0.4f, 24, 12);
                    return true;
                case "kurGather": SoulMotes(fx, fy, 10, 15, KrRed, true, 18); return true;
                case "kurSeal":
                    if (floor) ShockRing(fx, y + 0.4f, 40, 20, KrRed, true);
                    if (floor) ShockRing(fx, y + 0.4f, 26, 16, KrPale, true);
                    for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; KrFlame(fx + Mathf.Cos(a) * 11, y + 1 + Mathf.Sin(a) * 1.5f, 90, 6, 16, 0, 2); }
                    Petals(fx, y + 5, 10, Vector2.up, 1.4f, 1.8f, 2.0f, 46, 5);
                    return true;
                case "kurPlant":
                    if (floor) ShockRing(fx, y + 0.4f, 46, 16, KrRed, true);
                    if (floor) FloorCrack(fx, y, 10);
                    if (floor) Debris(fx, y, 7, 1.0f, 1.4f);
                    if (floor) Dust(fx, y, 9, 10);
                    shakeRequest = Mathf.Max(shakeRequest, 3.4f);
                    return true;
                case "kurAwaken":
                    Flash(fx, fy, KrRed, 46 * v, 14, 0.8f);
                    KrRing(fx, fy, 60 * v, 14); Twinkle(fx, fy, 22 * v, KrPale, 12);
                    if (floor) ShockRing(fx, y + 0.4f, 66 * v, 20, KrRed, true);
                    for (int i = 0; i < 7; i++) { int k = i; Later(k * 1.5f, () => { float a = Mathf.Lerp(20, 160, k / 6f); KrFlame(fx, fy, a, 17 * v, 17, 7, 13, -2.6f); }); }
                    Petals(fx, fy, 26, Vector2.up, Mathf.PI, 3.2f, 2.3f, 60, 4);
                    shakeRequest = Mathf.Max(shakeRequest, 4.5f);
                    return true;
                case "kurAim":
                    foreach (var b in new[] { "ball.l", "ball.r" }) if (bonePos?.Invoke(e.port, b) is Vector3 eye) EyeGlint(eye.x, eye.y, KrRed, 6);
                    SoulMotes(x, y + h * 0.4f, 14, 22, KrRed, true, 22);
                    return true;
                case "kurNine": // the falling strike lands: her cut from over their head to the ground, and everything goes up from under it
                    Flash(fx, fy, KrRed, 50, 16, 0.6f);
                    {
                        float deg = way > 0 ? -66 : -114; // (forward and down, the line the picture was cut along)
                        Vector2 d = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
                        LightStreak(fx - d.x * 62, fy - d.y * 62, deg, 92, 4.2f, 12, 20, KrRed, BehindZ);
                        LightStreak(fx - d.x * 58, fy - d.y * 58, deg, 84, 1.3f, 14, 22, KrPale, -3.1f);
                        KrArc(fx - way * 6, fy + 4, way > 0 ? -20 : 200, 84, 24, 34, 16, 6, 0, way * -80);
                    }
                    KrRing(fx, fy, 70, 16);
                    Petals(fx, fy, 18, Vector2.up, Mathf.PI, 3.4f, 2.2f, 60, 4);
                    shakeRequest = Mathf.Max(shakeRequest, 5);
                    Later(1, () => // (as they're sent flying)
                    {
                        Flash(fx, fy, KrRose, 74, 14, 0.8f);
                        KrRing(fx, fy, 110, 18);
                        for (int i = 0; i < 9; i++) KrFlame(fx, fy, i * 40 + 10, 24, 20, 8, 20, -2.6f);
                        for (int i = 0; i < 5; i++) Column(fx + (i - 2) * 6, y, 44 - 8 * Mathf.Abs(i - 2), 3.2f, i % 2 == 0 ? KrRed : KrPale, 18, (i - 2) * 9);
                        if (floor) ShockRing(fx, y + 0.4f, 90, 22, KrRed, true);
                        if (floor) FloorCrack(fx, y, 15);
                        if (floor) Debris(fx, y, 12, 1.2f, 2.0f);
                        if (floor) Dust(fx, y, 12, 14);
                        Petals(fx, fy, 34, Vector2.up, Mathf.PI, 4.6f, 2.5f, 80, 6);
                        shakeRequest = Mathf.Max(shakeRequest, 7);
                    });
                    return true;

                // --- the sim's (Engine/Kurenai.cs) ---
                case "kurPhantom": // she's gone; a copy of her still stands there
                    FighterView.Fox(e.port)?.LeaveCopy(24, 20);
                    KrPuff(x, y + h * 0.45f, h, 7);
                    if (floor) DirDust(x, y + 0.5f, -(int)e.dir, 5, 2.4f, 0.8f);
                    return true;
                case "kurPetals": FighterView.Fox(e.port)?.LeaveCopy(3, 16); KrPuff(x, y + h * 0.45f, h, 14); return true;
                case "kurDashCut":
                {
                    var d = new Vector2((float)e.dx, (float)e.dy);
                    float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    LightStreak(x + d.x * 14, y + d.y * 14, deg, 46, 2.6f, 10, 12, KrRed, -2.9f);
                    LightStreak(x + d.x * 16, y + d.y * 16, deg, 40, 1.0f, 12, 14, KrPale, -3.0f);
                    Later(5, () => KrArc(x + d.x * 26, y + d.y * 26, deg, 60, 11, 17, 13, 8, 0, way * -60));
                    Petals(x, y, 9, d, 0.35f, 4.2f, 2.0f, 40);
                    return true;
                }
                case "kurFox": // out of there, and here
                    KrPuff(x + (float)e.dx, y + h * 0.45f, h, 12);
                    Later(1, () => { KrPuff(x, y + h * 0.45f, h * 0.7f, 5); foreach (var b in new[] { "ball.l", "ball.r" }) if (bonePos?.Invoke(e.port, b) is Vector3 eye) EyeGlint(eye.x, eye.y, KrRed, 4); });
                    FighterView.Fox(e.port)?.LeaveCopy(6, 18);
                    return true;
                case "kurClone": KrPuff(x, y, h * 0.8f, 5); return true;
                case "kurEcho": // the same cut again, by nobody
                    KrArc(x, y, e.dir > 0 ? 20 : 160, 58, 9, 13, 11, 2, 0, (float)e.dir * -60);
                    StarBurst(x, y, KrRed, 8, 8);
                    return true;
                case "kurStepCut": // she goes through them behind the edge
                    LightStreak(x - way * 6, y + h * 0.42f, ahead, 44, 2.4f, 10, 13, KrRed, -2.9f);
                    LightStreak(x - way * 3, y + h * 0.42f, ahead, 38, 0.9f, 12, 15, KrPale, -3.0f);
                    Later(3, () => KrArc(x + way * 22, y + h * 0.42f, ahead, 62, 10, 15, 12, 7, 0, way * -60));
                    Petals(x + way * 8, y + h * 0.4f, 6, new Vector2(way, 0.1f).normalized, 0.4f, 3.4f, 1.9f, 36);
                    return true;
                case "kurMoonFull": // the sword can't hold any more
                {
                    if (bonePos?.Invoke(e.port, "sword") is Vector3 grip) { Twinkle(grip.x, grip.y + 7, 13, KrPale, 16); KrRing(grip.x, grip.y + 5, 34, 14); }
                    Flash(x, y - h * 0.5f, KrRed, h * 1.5f, 12, 0.6f);
                    if (floor) ShockRing(x, y - h + 0.4f, 46, 16, KrRed, true);
                    Petals(x, y - h * 0.5f, 12, Vector2.up, Mathf.PI, 2.4f, 2.0f, 46, 4);
                    return true;
                }
                case "kurMoon": // it leaves the sword
                {
                    bool whole = e.level >= 1;
                    float k = (float)e.r, dw = (float)e.dir, big = 0.7f + 0.6f * k + (whole ? 0.6f : 0);
                    KrArc(x - dw * 6, y, dw > 0 ? 0 : 180, 76, 10 * big, 16 * big, 13, 8, 0, dw * -80);
                    Flash(x, y, whole ? KrRose : KrRed, 18 * big, 9, 0.7f);
                    Petals(x, y, 4 + (int)(8 * k), new Vector2(dw, 0.1f).normalized, 0.8f, 2.6f, 2.0f, 38);
                    if (whole)
                    {
                        KrRing(x, y, 60, 14);
                        StarBurst(x + dw * 8, y, KrPale, 11, 7);
                        if (floor) { ShockRing((float)(FxFighter(e.port)?.x ?? x), (float)(FxFighter(e.port)?.y ?? y) + 0.4f, 70, 18, KrRed, true); DirDust(x - dw * 14, (float)(FxFighter(e.port)?.y ?? y) + 0.5f, -(int)dw, 9, 3.2f, 1.1f); }
                    }
                    shakeRequest = Mathf.Max(shakeRequest, whole ? 5 : 0.8f + 1.4f * k);
                    return true;
                }
                case "kurSwap": // each of them goes in a line of light to where the other was; (dx, dy): from here back to where she was
                {
                    float ox = x + (float)e.dx, oy = y + (float)e.dy, mid = h * 0.45f, len = Mathf.Sqrt((float)(e.dx * e.dx + e.dy * e.dy));
                    FighterView.Fox(e.port)?.LeaveCopy(2, 12, 0.6f, 0.6f, KrRed);
                    FighterView.Fox(e.port)?.GhostJump(ox, oy);
                    float deg = Mathf.Atan2(-(float)e.dy, -(float)e.dx) * Mathf.Rad2Deg;
                    LightStreak(ox, oy + mid + 1.6f, deg, len, 1.7f, 7, 13, KrRed, -2.9f);
                    LightStreak(x, y + mid - 1.6f, deg + 180, len, 0.9f, 7, 13, KrPale, -3.0f);
                    KrRing(ox, oy + mid, h * 1.1f, 10);
                    Later(2, () =>
                    {
                        KrPuff(x, y + mid, h, 10);
                        KrArc(x, y + mid, way > 0 ? 20 : 160, 70, h * 0.45f, h * 0.7f, 12, 2, 0, way * -70);
                        foreach (var b in new[] { "ball.l", "ball.r" }) if (bonePos?.Invoke(e.port, b) is Vector3 eye) EyeGlint(eye.x, eye.y, KrRed, 5);
                    });
                    return true;
                }
                case "kurNoGhost": Smoke(x, y - 4, 3); return true; // (nothing in the sword for it to live on)
                case "kurGhost": KrPuff(x - (float)e.dir * 8, y + h * 0.45f, h, 9); SoulMotes(x - (float)e.dir * 8, y + h * 0.4f, 12, 16, KrRed, true, 20); return true;
                case "kurGhostOut": KrPuff(x, y + h * 0.45f, h * 0.8f, e.level >= 1 ? 6 : 12); return true;
                case "kurGhostCut": GhostSwing(w, e); return true;
                case "kurSpirit": Petals(x, y, 12, Vector2.up, Mathf.PI, 2.4f, 2.2f, 56, 5); return true;
                case "kurSpiritOut": Smoke(x, y, 5); Petals(x, y, 8, Vector2.up, Mathf.PI, 1.0f, 2.0f, 50, 6); return true;
            }
            return false;
        }

        // The ghost's swing, drawn as its blow lands, wherever it has got to by then.
        void GhostSwing(SimWorld w, SimEvent e)
        {
            var mv = GameData.Character(FxFighter(e.port))?.Move(e.id);
            if (mv == null) return;
            string id = e.id;
            int port = e.port;
            float dir = (float)e.dir, first = mv.hitboxes != null && mv.hitboxes.Count > 0 ? mv.hitboxes[0].start : 6;
            Later(Mathf.Max(0, first - 2), () =>
            {
                var f = FxFighter(port);
                if (f == null || !f.ghostOn || f.ghostMove != id) return;
                float x = (float)f.ghostX, y = (float)f.ghostY + 8.5f, deg = dir > 0 ? 0 : 180;
                bool strong = id.EndsWith("smash");
                float size = strong ? 17 : 12;
                switch (id)
                {
                    case "utilt": case "usmash": case "uair": KrArc(x, y + 2, 90, 72, size * 0.75f, size, 12, 3, 0, dir * 60); break;
                    case "dsmash": KrArc(x, y - 6, 0, 80, size * 0.7f, size, 12, 4, 0, 60, true); KrArc(x, y - 6, 180, 80, size * 0.7f, size, 12, 4, 0, 60, true); break;
                    case "lowCut": KrArc(x, y - 7, deg, 78, size * 0.7f, size, 12, 4, 0, dir * -60, true); break;
                    case "bair": KrArc(x, y, 180 - deg, 66, size * 0.7f, size, 12, 4, 0, dir * 50); break;
                    case "dair": KrArc(x, y - 4, 270, 66, size * 0.7f, size, 12, 4, 0, dir * 50); break;
                    default: KrArc(x + dir * 2, y, deg, 66, size * 0.75f, size, 12, 5, 0, dir * -55); break;
                }
                Petals(x + dir * 8, y, strong ? 6 : 3, new Vector2(dir, 0.2f).normalized, 0.8f, 1.8f, 1.8f, 34);
            });
        }

        // Behind the whole moon as it goes: petals dropped, and a lick of fire at each point.
        public void KrWake(float x, float y, float r, int facing)
        {
            Petals(x - facing * r * 0.4f, y + Random.Range(-r, r), 1, new Vector2(-facing, 0.1f).normalized, 0.6f, 1.2f, 2.1f, 34);
            float side = Random.value < 0.5f ? 1 : -1;
            KrFlame(x - facing * r * 0.2f, y + side * r * 1.35f, facing > 0 ? 180 : 0, r * 0.8f, 9, 0, 3);
        }

        // A shot of hers ending where it is.
        public void KrSpent(float x, float y, float r, string visual)
        {
            if (visual != "kurenai_crescent" && visual != "kurenai_fullmoon") return;
            StarBurst(x, y, KrRed, r * 2.4f, 9);
            Petals(x, y, 6, Vector2.up, Mathf.PI, 1.6f, 1.9f, 36);
        }

        // One of her tails catches fire (FighterView.Tails.cs), its tip first seen.
        void TailCatches(int port, int tail)
        {
            if (!(bonePos?.Invoke(port, FighterView.ChargeTails[tail] + ".05") is Vector3 tip)) return;
            KrFlame(tip.x, tip.y, 90, 8, 13, 0, 2.4f, -2.2f);
            Twinkle(tip.x, tip.y, 6, KrPale, 9);
        }
        readonly Dictionary<int, int> tailsLit = new Dictionary<int, int>();

        // What goes on as long as it goes on.
        // Whoever her whole moon caught: hung in a red phase, two crescents closing round them over and over, petals drawn in.
        void RedPhase(SimWorld w, Fighter v)
        {
            if (v.psyHold <= 0 || v.psyHoldBy < 0 || !v.IsActive || v.state != FState.DIZZY || GameData.Character(FxFighter(v.psyHoldBy))?.kurenai == null) return;
            float h = HeightOf(v.port), x = (float)v.x, y = (float)v.y + h * 0.5f, beat = 0.5f + 0.5f * Mathf.Sin(w.frame * 0.35f);
            KeepFancy("krphase:" + v.port, VGlow, Vector4.zero, new Color(KrRed.r, KrRed.g, KrRed.b, 0.55f + 0.25f * beat), new Vector3(x, y, -2.8f), 0, Vector2.one * h * (1.5f + 0.12f * beat));
            KeepFancy("krphaseb:" + v.port, VGlow, Vector4.zero, new Color(KrDeep.r, KrDeep.g, KrDeep.b, 0.9f), new Vector3(x, y, 5), 0, Vector2.one * h * 2.4f);
            if (w.frame % 8 == 0) { float a = w.frame * 11 % 360; KrArc(x, y, a, 70, h * 0.62f, h * 0.80f, 16, 0, 0, 40, false, 0.1f); KrArc(x, y, a + 180, 70, h * 0.62f, h * 0.80f, 16, 0, 0, 40, false, 0.1f); }
            if (w.frame % 3 == 0) SoulMotes(x, y, 3, h * 0.9f, KrRed, true, 15);
        }

        void KurenaiLoops(SimWorld w)
        {
            foreach (var f in w.fighters) RedPhase(w, f);
            foreach (var f in w.fighters)
            {
                if (GameData.Character(f)?.kurenai == null || !f.IsActive || f.state == FState.RESPAWN || f.hitlag > 0) continue;
                int lit = Mathf.FloorToInt(7f * f.moon / GameData.Character(f).kurenai.moon.full);
                tailsLit.TryGetValue(f.port, out int was);
                if (f.charging && lit > was) TailCatches(f.port, Mathf.Clamp(lit - 1, 0, 6));
                tailsLit[f.port] = lit;
                if (lit >= 7 && w.frame % 5 == 0 && bonePos?.Invoke(f.port, FighterView.ChargeTails[w.frame / 5 % 7] + ".05") is Vector3 lick) KrFlame(lick.x, lick.y, 90 + Random.Range(-20f, 20f), Random.Range(3.4f, 4.8f), 11, 0, 1.6f); // (full: all of them burn)
                if (f.charging && f.move == "nspecial" && w.frame % 3 == 0)
                {
                    float k = Mathf.Clamp01(f.moon / (float)GameData.Character(f).kurenai.moon.full);
                    if (bonePos?.Invoke(f.port, "sword") is Vector3 at)
                    {
                        SoulMotes(at.x, at.y, 2 + (int)(3 * k), 9 + 7 * k, KrRed, true, 13);
                        Flash(at.x, at.y, KrRed, 6 + 8 * k, 5, 0.3f + 0.3f * k);
                    }
                    if (k >= 1 && w.frame % 12 == 0) KrRing((float)f.x, (float)f.y + 9, 20, 9);
                }
                if (f.state == FState.SPECIAL && f.move == "super2" && f.stateFrame >= 24 && f.stateFrame <= 44 && w.frame % 2 == 0) // (nothing stops her: fire all round her)
                    KrFlame((float)f.x + Random.Range(-8f, 8f), (float)f.y + Random.Range(0f, 6f), 90, Random.Range(7f, 11f), 12, 0, 5);
                if (f.spiritLeft <= 0) continue;
                bool dying = f.spiritLeft < 120 && w.frame / 6 % 2 == 0; // (it gutters before it goes out)
                if (w.frame % 2 == 0 && !dying)
                {
                    int i = w.frame / 2 % KrTips.Length;
                    if (bonePos?.Invoke(f.port, KrTips[i]) is Vector3 tip)
                        KrFlame(tip.x, tip.y, 90 + Random.Range(-22f, 22f) + Mathf.Clamp((float)f.vx * 18, -55, 55), Random.Range(3.6f, 5.4f), 11, 0, 1.6f);
                }
                if (w.frame % 26 == 0 && !dying) foreach (var b in new[] { "ball.l", "ball.r" }) if (bonePos?.Invoke(f.port, b) is Vector3 eye) EyeGlint(eye.x, eye.y, KrRed, 5);
                if (w.frame % 9 == 0) Petals((float)f.x, (float)f.y + 11, 1, Vector2.up, 1.4f, 0.9f, 1.7f, 40, 6);
            }
        }
    }
}
