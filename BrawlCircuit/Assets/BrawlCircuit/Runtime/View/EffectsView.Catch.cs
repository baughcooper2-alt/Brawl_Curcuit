// Catching and being caught (EffectsView's part), for every fighter:
//   * a parry catching a blow (only then: letting go of the shield on its own shows nothing), or a counter move the
//     moment it's pressed (its first frame: counterReady; a blow it then catches lands as on a shield and it strikes
//     back) (CounterFlash): a big deep-blue four-pointed star just in front
//     of them, leaning up a little, bigger than they are, with a pale blue heart, a wide soft blue glow round it and a
//     half circle sweeping round it; in 10 frames both turn a quarter turn, the star squashing into a long thin line and
//     the half circle shrinking, and they're gone. A caught blow shows as a hit on a shield would (ShieldImpact: a
//     swirling white circle where it struck), not as a hit. (A parry or a counter that catches one, their body flashes
//     white twice: FighterView.Blink, from GameLoop.)
//   * a grab (GrabFlash): a quick bright yellow swirl round whoever's caught, shrinking away over 4 frames; four bright
//     blue streaks in an X closing in on them for 2 frames, purple for the 3rd; a faint purple glow on them for the 4th.
//     (They flash yellow twice: FighterView.Blink.)
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color CatchBlue = new Color(0.12f, 0.45f, 1f), CatchPale = new Color(0.55f, 0.82f, 1f), CatchGlow = new Color(0.08f, 0.3f, 1f);
        static readonly Color GrabYellow = new Color(1f, 0.9f, 0.2f), GrabBlue = new Color(0.25f, 0.65f, 1f), GrabPurple = new Color(0.7f, 0.3f, 1f);

        void CounterFlash(int port)
        {
            var f = FxFighter(port);
            if (f == null) return;
            float h = (float)GameData.Character(f.charId).height;
            int face = f.facing >= 0 ? 1 : -1;
            float cx = (float)f.x + face * h * 0.38f, cy = (float)f.y + h * 0.55f, r = h * 0.7f;
            float tilt = face * 18; // leaning up toward the way they face
            const float life = 10;
            // the wide soft glow round it all, swelling a little as it fades
            MeshFx(GlowDiscMesh(), CatchGlow, true, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(cx, cy, -2.9f);
                fx.go.transform.localScale = Vector3.one * r * 2.4f * (0.85f + 0.3f * t);
                fx.mat.SetColor("_Color", new Color(CatchGlow.r, CatchGlow.g, CatchGlow.b, 0.6f * (1 - t) * (1 - t)));
            }, vertexColors: true);
            // its glow, the star (a glowing blue copy of it a little bigger behind, deep blue, a pale blue heart), the half
            // circle round it
            MeshFx(GlowDiscMesh(), CatchBlue, true, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(cx, cy, -3);
                fx.go.transform.localScale = Vector3.one * r * 1.5f * (1 - 0.35f * t);
                fx.mat.SetColor("_Color", new Color(CatchBlue.r, CatchBlue.g, CatchBlue.b, 0.95f * (1 - t)));
            }, vertexColors: true);
            foreach (var (c, k, z) in new[] { (CatchGlow, 1.25f, -3.15f), (CatchBlue, 1f, -3.2f), (CatchPale, 0.5f, -3.3f) })
                MeshFx(StarMesh(), c, true, life, (fx, t) =>
                {
                    fx.go.transform.localPosition = new Vector3(cx, cy, z);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, tilt + face * 90 * t);
                    // squashing into a long thin line as it turns
                    fx.go.transform.localScale = new Vector3(r * k * (1 + 0.5f * t), r * k * Mathf.Lerp(1, 0.07f, t), 1);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, (t < 0.6f ? 1 : (1 - t) * 2.5f) * (k > 1 ? 0.6f : 1)));
                });
            MeshFx(HalfArcMesh(), CatchBlue, true, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(cx, cy, -3.25f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, tilt + 45 + face * 90 * t);
                fx.go.transform.localScale = Vector3.one * r * Mathf.Lerp(1.2f, 0.55f, t);
                fx.mat.SetColor("_Color", new Color(CatchBlue.r, CatchBlue.g, CatchBlue.b, 1 - t * t));
            }, vertexColors: true);
        }

        void GrabFlash(int port)
        {
            var f = FxFighter(port);
            if (f == null) return;
            float h = (float)GameData.Character(f.charId).height;
            float cx = (float)f.x, cy = (float)f.y + h * 0.5f, r = h * 0.6f;
            // the art pack's clamp snapping shut (four brackets closing on a white-gold flash) at the hand reaching out;
            // without it, the swirl and streaks below
            if (HasSheet("grab-flash"))
            {
                Sheet("grab-flash", cx + (f.facing >= 0 ? 1 : -1) * h * 0.35f, cy, h * 1.1f, Color.white, true, 0, false, 1.3f, -3.4f);
                return;
            }
            // the yellow swirl: two sweeping arcs turning round them, shrinking away
            for (int i = 0; i < 2; i++)
            {
                float a0 = i * 180;
                MeshFx(HalfArcMesh(), GrabYellow, true, 4, (fx, t) =>
                {
                    fx.go.transform.localPosition = new Vector3(cx, cy, -3.2f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, a0 - 140 * t);
                    fx.go.transform.localScale = Vector3.one * r * Mathf.Lerp(1.1f, 0.45f, t);
                    fx.mat.SetColor("_Color", new Color(GrabYellow.r, GrabYellow.g, GrabYellow.b, t < 0.75f ? 1 : (1 - t) * 4));
                }, vertexColors: true);
            }
            // four streaks in an X closing in on them: blue for two frames, purple for the third
            for (int i = 0; i < 4; i++)
            {
                float a = (45 + 90 * i) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float deg = Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg; // (the streak's point toward them)
                MeshFx(StreakMesh(), GrabBlue, true, 3, (fx, t) =>
                {
                    float dist = h * Mathf.Lerp(0.95f, 0.3f, t);
                    fx.go.transform.localPosition = new Vector3(cx + d.x * dist, cy + d.y * dist, -3.4f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, deg);
                    fx.go.transform.localScale = new Vector3(h * 0.42f, h * 0.07f, 1);
                    var c = t < 2f / 3 ? GrabBlue : GrabPurple;
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1));
                });
            }
            // the faint purple glow on them, for the last frame
            Later(3, () => MeshFx(GlowDiscMesh(), GrabPurple, true, 1, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(cx, cy, -2.8f);
                fx.go.transform.localScale = new Vector3(h * 0.55f, h * 0.7f, 1);
                fx.mat.SetColor("_Color", new Color(GrabPurple.r, GrabPurple.g, GrabPurple.b, 0.4f));
            }, vertexColors: true));
        }

        // A half circle of radius 1 (vertex alpha: the Trail shader), thickest in its middle and tapering to points at both
        // ends, from angle 0 round to 180 degrees.
        static Mesh halfArcMesh;
        static Mesh HalfArcMesh()
        {
            if (halfArcMesh != null) return halfArcMesh;
            const int n = 24;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = u * Mathf.PI, w = 0.14f * Mathf.Sin(u * Mathf.PI);
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                float alpha = Mathf.Sin(u * Mathf.PI) * 0.6f + 0.4f;
                v.Add(dir * (1 + w)); c.Add(new Color(1, 1, 1, alpha));
                v.Add(dir * (1 - w)); c.Add(new Color(1, 1, 1, alpha));
                if (i == 0) continue;
                int b = (i - 1) * 2;
                t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
            }
            halfArcMesh = new Mesh { name = "half arc" };
            halfArcMesh.SetVertices(v);
            halfArcMesh.SetColors(c);
            halfArcMesh.SetTriangles(t, 0);
            halfArcMesh.RecalculateBounds();
            return halfArcMesh;
        }
    }
}
