using UnityEngine;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.View
{
    // Echo's sound: every "echo..." effect his moves call for (the "fx" events in characters/echo.json, written from
    // tools/anim/echo.py). All of it is drawn here from arcs and rings of purple light, so what reaches across the screen is
    // the sound, never his arms. e.x, e.y: his feet; e.dx, e.dy: where the effect sits from them; e.r: its size.
    public partial class EffectsView
    {
        static readonly Color EchoViolet = new Color(0.66f, 0.30f, 1f), EchoPale = new Color(0.90f, 0.76f, 1f), EchoDeep = new Color(0.42f, 0.12f, 0.80f);

        static readonly Dictionary<(int, int), Mesh> echoArcs = new Dictionary<(int, int), Mesh>();

        // A band of an arc, outer radius 1, centred on +X, `half` degrees either side, `thick` % deep, tapered to its ends.
        static Mesh EchoArcMesh(int half, int thick)
        {
            if (echoArcs.TryGetValue((half, thick), out var m) && m != null) return m;
            const int n = 28;
            var v = new Vector3[(n + 1) * 2];
            var tris = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n * 2 - 1, a = u * half * Mathf.Deg2Rad;
                float depth = thick / 100f * (half >= 180 ? 1 : Mathf.Sqrt(Mathf.Max(0, 1 - u * u)));
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                v[i * 2] = d;
                v[i * 2 + 1] = d * (1 - depth);
                if (i == n) break;
                int k = i * 2;
                tris[i * 6] = k; tris[i * 6 + 1] = k + 2; tris[i * 6 + 2] = k + 1;
                tris[i * 6 + 3] = k + 2; tris[i * 6 + 4] = k + 3; tris[i * 6 + 5] = k + 1;
            }
            return echoArcs[(half, thick)] = MakeMesh(v, tris);
        }

        // Big flashes and rings burst behind the fighters, so whoever's hitting and whoever's hit are never lost in them.
        const float BehindZ = 8, FloorTilt = 90, FloorDeep = 0.62f; // (a floor ring is squashed front to back, so it stays on a narrow deck)

        // An arc of light growing from `from` to `to` across, facing `deg`, sliding `slide` along that way; it starts `wait` frames in.
        void EchoArc(float x, float y, float deg, int half, int thick, float from, float to, Color c, float life, float slide = 0, float wait = 0, float spin = 0, float alpha = 0.9f)
        {
            if (whiteSwing) // (the bright thin copy laid over each is left out: one clean arc)
            {
                if (thick > 14) WhiteArc(x, y, deg, half, thick / 100f, from, to, life, slide, wait, spin, own: EchoLook);
                return;
            }
            float w0 = wait / (life + wait);
            var dir = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0);
            var made = MeshFx(EchoArcMesh(half, thick), c, true, life + wait, (fx, t) =>
            {
                float u = Mathf.Clamp01((t - w0) / (1 - w0)), e = 1 - (1 - u) * (1 - u);
                fx.go.transform.localPosition = new Vector3(x, y, -2.7f) + dir * (slide * e);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, deg + spin * (e - 0.5f));
                fx.go.transform.localScale = Vector3.one * Mathf.Lerp(from, to, e);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, t < w0 ? 0 : alpha * (1 - u * u)));
            });
            made.wait = wait;
        }

        // A whole ring, facing the camera or lying flat (tilted a little to the camera so it reads as a ring on the floor).
        void EchoRing(float x, float y, float from, float to, Color c, float life, bool flat = false, float wait = 0, int thick = 14, float rise = 0)
        {
            if (whiteSwing)
            {
                if (c != EchoPale && c != DkLilac && c != DkYellow && c != EchoDeep) WhiteArc(x, y, 0, 180, thick / 100f, from, to, life, 0, wait, 0, flat, rise, own: EchoLook);
                return;
            }
            float w0 = wait / (life + wait), z = !flat && Mathf.Max(from, to) > 7 ? BehindZ : -2.7f;
            var made = MeshFx(EchoArcMesh(180, thick), c, true, life + wait, (fx, t) =>
            {
                float u = Mathf.Clamp01((t - w0) / (1 - w0)), e = 1 - (1 - u) * (1 - u);
                fx.go.transform.localPosition = new Vector3(x, y + rise * e, z);
                fx.go.transform.localRotation = flat ? Quaternion.Euler(FloorTilt, 0, 0) : Quaternion.identity;
                float s = Mathf.Lerp(from, to, e);
                fx.go.transform.localScale = new Vector3(s, flat ? s * FloorDeep : s, 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, t < w0 ? 0 : 0.9f * (1 - u * u)));
            });
            made.wait = wait;
        }

        // A bar of light from the floor up (the belt's equalizer).
        void EchoBar(float x, float y, float width, float height, float beat, float life)
        {
            Spawn(PrimitiveType.Cube, EchoViolet, true, life, (fx, t) =>
            {
                float h = height * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 14 + beat)));
                fx.go.transform.localPosition = new Vector3(x, y + h / 2, -2.7f);
                fx.go.transform.localRotation = Quaternion.identity;
                fx.go.transform.localScale = new Vector3(width, h, 0.1f);
                fx.mat.SetColor("_Color", new Color(EchoViolet.r, EchoViolet.g, EchoViolet.b, 0.85f * (1 - t * t)));
            });
        }

        // One of Echo's own events: true when it was his and is drawn.
        bool EchoFx(SimEvent e)
        {
            if (e.type == "hit" && e.move == "proj:sonarDisc") EchoMark(e); // (and the hit itself as any other)
            if (e.type == "djump" && FxFighter(e.port)?.charId == "echo")
            {
                // a faint ring of air pushed down under his wings; the last flap's is smaller and dimmer
                var me = FxFighter(e.port);
                bool last = me.jumpsUsed >= 1 + GameData.Character("echo").doubleJumps;
                var c = Color.Lerp(EchoViolet, EchoDeep, last ? 0.7f : 0.15f) * (last ? 0.6f : 0.8f);
                EchoRing((float)e.x, (float)e.y + 3, 2.5f, last ? 6 : 9, c, last ? 20 : 15, true, 0, 16, -3);
                return true;
            }
            if (e.type == "airdodge" && FxFighter(e.port)?.charId == "echo")
            {
                // out of phase: a violet shimmer round him and a sound-ring silhouette left behind
                float ax = (float)e.x, ay = (float)e.y + 8;
                for (int i = 0; i < 3; i++) EchoRing(ax, ay, 9 - i * 2, 5 - i, i == 1 ? EchoPale : EchoViolet, 20, false, i * 4, 8);
                Flash(ax, ay, EchoDeep, 11, 16, 0.4f);
                return true;
            }
            if (e.type == "catch" && e.id == "sonarDisc") // the disc back at his gauntlet: a ping
            {
                Flash((float)e.x, (float)e.y, EchoPale, 5, 8, 0.9f);
                EchoRing((float)e.x, (float)e.y, 1, 6, EchoViolet, 14);
                return true;
            }
            if (e.type == null || !e.type.StartsWith("echo")) return false;
            var f = FxFighter(e.port);
            int s = f != null ? f.facing : 1;
            float x = (float)(e.x + e.dx), y = (float)(e.y + e.dy), r = Mathf.Max(1, (float)e.r);
            float ahead = s > 0 ? 0 : 180;
            // a swing's sound is hard-edged violet waves going the way the hit goes (his supers keep their big soft light)
            if (Fx60On && f != null && WhiteMove(f.move) && e.type != "echoGather")
            {
                if (EchoAim(e, f.move, s, x, y, r)) return true;
                whiteSwing = true;
            }
            try { return EchoDraw(e, f, s, x, y, r, ahead); }
            finally { whiteSwing = false; }
        }

        // Violet with a deep edge: reads on a bright stage and on a dark one.
        static readonly AnimeLook EchoLook = Look(Motif.Sound, "#6418dc", "#cc8dff", "#ffffff", "#0c1240", "#3a2a9e", "#19d3c5", "#e6fffb", "#7dfff0");

        // Sound sent one way: `n` crescents out of one spot, one inside the other, the first going furthest. The tip of the first
        // ends `reach` from there, which is where the move stops hitting.
        void EchoWaves(float x, float y, float deg, int half, float reach, int n, float life, float every = 1.5f, float thick = 1.15f)
        {
            for (int i = 0; i < n; i++)
            {
                float to = reach * (1 - 0.62f * i / Mathf.Max(1, n)), deep = Mathf.Clamp(thick / to, 0.09f, 0.24f);
                WhiteArc(x, y, deg, half, deep, to * 0.45f, to, life - i, 0, i * every, 0, own: EchoLook);
            }
        }

        // A swing's sound, aimed: false if this effect has no one direction (a bubble, a spin, a ring on the floor) and is drawn as it is.
        // (e.x, e.y) is his feet, and every reach below is measured from them against the move's hit areas in characters/echo.json.
        bool EchoAim(SimEvent e, string move, int s, float x, float y, float r)
        {
            float cx = (float)e.x, cy = (float)e.y, ahead = s > 0 ? 0 : 180;
            int side = x < cx ? -1 : 1;                       // the way it goes, for one that can go back
            float out_ = side > 0 ? 0 : 180;
            switch (e.type)
            {
                case "echoSpark": EchoWaves(x - s * 3, y, ahead, 40, 5, 2, 10); return true;               // off a fist
                case "echoArc": EchoWaves(cx + s * 2.2f, y, ahead, 56, x * s - cx * s + 0.5f + r * 0.1f, 2, 11); return true; // off a cross: wider
                case "echoArcLow": // a wing low across the floor
                    WhiteArc(x - s * r * 0.7f, Mathf.Max(0.6f, y), ahead, 80, 0.24f, r * 1.2f, r * 1.4f, 13, 0, 0, s * 90, true, own: EchoLook);
                    EchoWaves(cx + s * 2.5f, cy + 1, ahead + s * 12, 30, 8, 2, 12);
                    return true;
                case "echoDome": // the bubble he keeps round him
                    WhiteArc(x, y, 90, 180, 0.14f, r * 0.8f, r * 1.04f, 15, 0, 0, 40, own: EchoLook);
                    return true;
                case "echoFlash": return true;                                                             // (the waves show where it came from)
                case "echoCone": EchoWaves(x - s * 2, y, ahead, 36, r * 1.1f, 4, 16); return true;
                case "echoUp": EchoWaves(x, y - 2.5f, 90, 34, r * 1.6f, 3, 14); return true;               // straight up off his fist
                case "echoDown": EchoWaves(x, y + 3, -90, 62, r * 0.75f, 4, 17); return true;
                case "echoSlip": EchoWaves(x, y + 2, -90, 42, r * 1.1f, 2, 11); return true;               // under his feet, the way he falls
                case "echoTwin": EchoWaves(x, y, 0, 38, r * 1.15f, 3, 15); EchoWaves(x, y, 180, 38, r * 1.15f, 3, 15); return true;
                case "echoPillar": EchoWaves(x, y, 90, 26, r * 0.95f, 5, 20, 1.5f, 1.9f); shakeRequest = Mathf.Max(shakeRequest, 2.5f); return true;
                case "echoBlast": // the clap: a wide cone thrown forward
                    EchoWaves(cx + s * 2, y, ahead, 48, r * 1.2f, 4, 20, 1.5f, 1.9f);
                    Dust(x, cy, 6, r * 0.3f);
                    shakeRequest = Mathf.Max(shakeRequest, 3.5f);
                    return true;
                case "echoRing":
                    if (move.StartsWith("getup")) { EchoWaves(cx + side, y, out_, 40, 8.4f, 2, 12); return true; }
                    if (move == "ftilt") { EchoWaves(cx + s * 2, y + 0.4f, ahead, 34, 7, 3, 13); return true; }          // off his heel
                    if (move == "bair") { EchoWaves(cx + side, y, out_, 42, 8.6f, 3, 13); return true; }                 // off both heels, behind him
                    EchoWaves(cx, y, ahead, 62, r * 1.75f, 2, 13);                                                      // off his chest
                    return true;
                case "echoFloor": // a stomp: along the floor both ways, over the ring it leaves
                    if (r > 9) for (int i = -1; i <= 1; i += 2) EchoWaves(x + i * 1.5f, cy + 1, 90 - i * 72, 24, r * 0.98f, 3, 16);
                    return false;
            }
            return false;
        }

        bool EchoDraw(SimEvent e, Fighter f, int s, float x, float y, float r, float ahead)
        {
            switch (e.type)
            {
                case "echoSpark": // a fist or a palm landing
                    Flash(x, y, EchoPale, r * 1.1f, 7, 0.85f);
                    EchoRing(x, y, r * 0.3f, r * 1.2f, EchoViolet, 11);
                    Sparks(x, y, EchoPale, 5, 0.9f, 12);
                    break;
                case "echoArc": // the trail behind a cross
                    EchoArc(x - s * r * 0.8f, y, ahead + s * 12, 62, 26, r * 0.8f, r * 1.15f, EchoViolet, 13, 0, 0, s * -50);
                    EchoArc(x - s * r * 0.8f, y, ahead + s * 12, 50, 10, r * 0.75f, r * 1.1f, EchoPale, 10, 0, 0, s * -50);
                    break;
                case "echoArcLow": // a wing's ribbon along the floor
                    for (int i = 0; i < 2; i++)
                        MeshFx(EchoArcMesh(80, 30 - i * 18), i == 0 ? EchoViolet : EchoPale, true, 15, (fx, t) =>
                        {
                            fx.go.transform.localPosition = new Vector3(x - s * r * 0.7f, Mathf.Max(0.6f, y), -2.7f);
                            fx.go.transform.localRotation = Quaternion.Euler(FloorTilt, 0, ahead + s * Mathf.Lerp(60, -30, Mathf.Sqrt(t)));
                            fx.go.transform.localScale = Vector3.one * r * 1.3f;
                            var c = i == 0 ? EchoViolet : EchoPale;
                            fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.85f * (1 - t * t)));
                        });
                    break;
                case "echoCone": // a gust pushed out ahead
                    for (int i = 0; i < 4; i++) EchoArc(x, y, ahead, 34, 16, r * 0.25f, r * 1.1f, i % 2 == 0 ? EchoViolet : EchoPale, 15, r * 0.5f, i * 3);
                    break;
                case "echoUp": // the same, straight up out of the goggles
                    Flash(x, y, EchoPale, r * 0.5f, 8, 0.8f);
                    for (int i = 0; i < 4; i++) EchoArc(x, y, 90, 30, 16, r * 0.25f, r * 1.05f, i % 2 == 0 ? EchoViolet : EchoPale, 15, r * 0.6f, i * 3);
                    break;
                case "echoDown": // a cone thrown down under him, pushing whoever's there away
                    for (int i = 0; i < 5; i++) EchoArc(x, y, -90, 40, 15, r * 0.25f, r * 1.2f, i % 2 == 0 ? EchoViolet : EchoPale, 17, r * 0.8f, i * 3);
                    Flash(x, y, EchoPale, r * 0.6f, 8, 0.7f);
                    break;
                case "echoRing": // a ring off a heel or the soles
                    EchoRing(x, y, r * 0.3f, r * 1.2f, EchoViolet, 13);
                    EchoRing(x, y, r * 0.2f, r * 0.8f, EchoPale, 11, false, 2, 10);
                    break;
                case "echoFloor": // a shockwave along the floor, and its dust
                    EchoRing(x, 0.6f + y, r * 0.25f, r * 1.25f, EchoViolet, 20, true, 0, 18);
                    EchoRing(x, 0.7f + y, r * 0.2f, r * 0.95f, EchoPale, 17, true, 4, 9);
                    Dust(x, y, 10, r * 0.8f);
                    shakeRequest = Mathf.Max(shakeRequest, r > 14 ? 3 : 1.5f);
                    break;
                case "echoFlash":
                    Flash(x, y, EchoPale, r, 8, 0.85f);
                    break;
                case "echoGather": // sound drawn in: rings closing on him
                    for (int i = 0; i < 4; i++) EchoRing(x, y, r * (1.3f + i * 0.12f), r * 0.2f, i % 2 == 0 ? EchoViolet : EchoPale, 16, false, i * 4, 8);
                    break;
                case "echoBlast": // the clap: one huge ring
                    Flash(x, y, EchoPale, r * 0.9f, 10, 0.95f);
                    EchoRing(x, y, r * 0.2f, r * 1.5f, EchoViolet, 22, false, 0, 22);
                    EchoRing(x, y, r * 0.2f, r * 1.2f, EchoPale, 18, false, 3, 9);
                    EchoRing(x, y, r * 0.1f, r * 0.9f, EchoDeep, 18, false, 6, 14);
                    Sparks(x, y, EchoPale, 12, 1.8f, 18);
                    shakeRequest = Mathf.Max(shakeRequest, r > 20 ? 8 : 3.5f);
                    break;
                case "echoPillar": // a column of sound: rings stacked up from him
                    for (int i = 0; i < 6; i++) EchoRing(x, y + i * r * 0.38f, r * 0.3f, r * (0.62f + 0.05f * i), i % 2 == 0 ? EchoViolet : EchoPale, 17, true, i * 2, 18, r * 0.5f);
                    Flash(x, y, EchoPale, r * 0.6f, 9, 0.8f);
                    shakeRequest = Mathf.Max(shakeRequest, 2.5f);
                    break;
                case "echoDome": // a field round him (his neutral air), or the whole screen's (his final smash)
                    EchoRing(x, y, r * 0.9f, r * 1.06f, EchoViolet, 14, false, 0, 9);
                    EchoRing(x, y, r * 0.6f, r * 1.02f, EchoPale, 12, false, 1, 4);
                    Flash(x, y, EchoDeep, r * 1.05f, 13, 0.32f);
                    break;
                case "echoCrescent": // a wing's slice, all the way round
                    EchoArc(x, y, ahead, 95, 30, r * 0.85f, r * 1.1f, EchoViolet, 15, 0, 0, s * -170);
                    EchoArc(x, y, ahead, 80, 10, r * 0.85f, r * 1.12f, EchoPale, 13, 0, 0, s * -170);
                    break;
                case "echoCrescentUp": // a flip kick's, over his head
                    EchoArc(x, y, 90, 80, 28, r * 0.85f, r * 1.1f, EchoViolet, 15, 0, 0, s * 130);
                    EchoArc(x, y, 90, 66, 10, r * 0.85f, r * 1.12f, EchoPale, 13, 0, 0, s * 130);
                    break;
                case "echoSlip": // the slipstream off a dive
                    for (int i = -1; i <= 1; i++) EchoArc(x + i * r * 0.28f, y + r * 0.3f, 90, 16, 12, r * 0.6f, r * 1.4f, i == 0 ? EchoPale : EchoViolet, 12, r * 0.5f, Mathf.Abs(i) * 2, 0, 0.7f);
                    break;
                case "echoTwin": // both ways at once
                    Flash(x, y, EchoPale, r * 0.6f, 8, 0.8f);
                    for (int i = 0; i < 3; i++)
                    {
                        EchoArc(x, y, 0, 40, 16, r * 0.3f, r, i == 1 ? EchoPale : EchoViolet, 15, r * 0.7f, i * 3);
                        EchoArc(x, y, 180, 40, 16, r * 0.3f, r, i == 1 ? EchoPale : EchoViolet, 15, r * 0.7f, i * 3);
                    }
                    break;
                case "echoTether": // a short line of sound out to whoever he's after, and a ring clamping shut
                {
                    float hx = (float)e.x + s * 3, len = Mathf.Abs(x - hx);
                    for (int i = 0; i < 4; i++) EchoRing(hx + s * len * (i + 0.5f) / 4, y, 1.1f, 0.6f, EchoViolet, 12, false, i, 26);
                    EchoRing(x, y, r * 1.2f, r * 0.45f, EchoPale, 13, false, 3, 16);
                    break;
                }
                case "echoPing": // a sonar ping: thin rings going out
                    for (int i = 0; i < 2; i++) EchoRing(x, y, r * 0.15f, r * 1.3f, i == 0 ? EchoPale : EchoViolet, 24, false, i * 8, 6);
                    break;
                case "echoBars": // the belt's equalizer
                    for (int i = -3; i <= 3; i++) EchoBar(x + i * r * 0.22f, y, r * 0.13f, r * (0.9f - 0.12f * Mathf.Abs(i)), i * 1.7f, 26);
                    break;
                case "echoShimmer":
                    Flash(x, y, EchoViolet, r * 0.9f, 18, 0.35f);
                    Sparks(x, y, EchoPale, 9, 0.7f, 22);
                    break;
                case "echoRadar": // a dish's sweep: a ring and a wedge turning round it
                    EchoRing(x, y, r * 0.95f, r, EchoViolet, 34, false, 0, 6);
                    MeshFx(EchoArcMesh(24, 96), EchoPale, true, 34, (fx, t) =>
                    {
                        fx.go.transform.localPosition = new Vector3(x, y, -2.7f);
                        fx.go.transform.localRotation = Quaternion.Euler(0, 0, 90 - s * 360 * t);
                        fx.go.transform.localScale = Vector3.one * r;
                        fx.mat.SetColor("_Color", new Color(EchoPale.r, EchoPale.g, EchoPale.b, 0.45f * (1 - t * t)));
                    });
                    break;
            }
            return true;
        }

        // His disc found someone: a target ring glows over their head for a moment.
        void EchoMark(SimEvent e)
        {
            var v = FxFighter(e.port);
            if (v == null) return;
            float x = (float)v.x, y = (float)v.y + HeightOf(e.port) + 5;
            for (int i = 0; i < 2; i++) EchoRing(x, y, i == 0 ? 6 : 2.6f, i == 0 ? 3.4f : 1.2f, i == 0 ? EchoViolet : EchoPale, 34, false, 0, i == 0 ? 14 : 30);
            for (int i = 0; i < 4; i++) EchoArc(x, y, i * 90, 7, 34, 5.5f, 4.4f, EchoPale, 34);
        }

        // The rings his tuck roll leaves behind him; and while he holds a charge, sound drawn in to his gauntlets, faster and
        // brighter the longer it's held, his goggles lighting up with it.
        void EchoTrails(SimWorld w)
        {
            foreach (var f in w.fighters)
            {
                if (f.charId != "echo" || !f.charging) continue;
                float k = Mathf.Clamp01(f.chargeFrames / (f.move == "nspecial" ? 300f : 60f));
                if (f.chargeFrames % (k > 0.6f ? 6 : 10) != 1) continue;
                foreach (var hand in new[] { "hand.l", "hand.r" })
                {
                    var at = bonePos?.Invoke(f.port, hand) ?? new Vector3((float)f.x, (float)f.y + 8, 0);
                    EchoRing(at.x, at.y, 5 + 3 * k, 1.2f, k > 0.6f ? EchoPale : EchoViolet, 13, false, 0, 10);
                }
                var eyes = bonePos?.Invoke(f.port, "head") ?? new Vector3((float)f.x, (float)f.y + 13, 0);
                Flash(eyes.x + f.facing * 2, eyes.y + 3, EchoPale, 1.5f + 3.5f * k, 11, 0.3f + 0.5f * k);
            }
            foreach (var f in w.fighters)
                if (f.charId == "echo" && Rolling(f.state) && f.stateFrame % 5 == 2)
                    EchoRing((float)f.x, (float)f.y + 6, 5.5f, 3.5f, EchoViolet * 0.8f, 16, false, 0, 9);
        }
    }
}
