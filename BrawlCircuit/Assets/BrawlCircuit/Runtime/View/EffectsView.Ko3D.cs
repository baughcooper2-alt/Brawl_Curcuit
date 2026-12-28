// The KO in 3D: one of six solid bursts (KoBurst3D: lightning, a torn hole, fire, ice, water, broken blocks) thrown back
// into the screen from where the fighter left it, behind the stage and in front of it, on the KO layer. They come round in a shuffled order, so every six KOs
// show all six and none comes twice running.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static Shader ko3dShader;
        readonly List<int> koBag = new List<int>();
        int koLast = -1;

        // each style's glow behind it and its flash over the screen
        static readonly Color[] KoGlow =
        {
            new Color(0.25f, 0.85f, 1f), new Color(0.72f, 0.3f, 1f), new Color(1f, 0.5f, 0.12f),
            new Color(0.55f, 0.88f, 1f), new Color(0.2f, 0.85f, 0.85f), new Color(1f, 0.25f, 0.7f),
        };

        KoBurst3D.Style NextKo()
        {
            if (koBag.Count == 0)
                for (int i = 0; i < KoBurst3D.Names.Length; i++) koBag.Add(i);
            int k = UnityEngine.Random.Range(0, koBag.Count);
            if (koBag[k] == koLast) k = (k + 1) % koBag.Count;
            koLast = koBag[k];
            koBag.RemoveAt(k);
            return (KoBurst3D.Style)koLast;
        }

        // at: the KO point on the KO layer; back: the way they came; col: the player's colour. False without the shader.
        // It's thrown in depth, not just across the screen: a big fan sweeps away behind the stage, a smaller, quicker one
        // comes at the camera in front of it (gone sooner, so it never sits over whoever is still fighting), and a cone of
        // light in the player's colour with hoops running back along it goes through both.
        bool Ko3D(Vector2 at, Vector2 back, float halfW, Color col)
        {
            if (ko3dShader == null) ko3dShader = Shader.Find("BrawlCircuit/KoSolid");
            if (ko3dShader == null) return false;
            bool calm = BrawlCircuit.Render.PostFx.reducedMotion;
            // into the screen from the edge they crossed, leaning the way they came
            var into = Vector2.zero;
            if (Mathf.Abs(at.x) > halfW - 0.2f) into.x = -Mathf.Sign(at.x);
            if (Mathf.Abs(at.y) > 0.8f) into.y = -Mathf.Sign(at.y);
            var dir = back + into.normalized * 1.4f;
            dir = dir.sqrMagnitude < 0.01f ? back : dir.normalized;
            // from the very edge, so its root is off the screen
            var root0 = at + new Vector2(into.x == 0 ? 0 : -into.x * 0.12f, into.y == 0 ? 0 : -into.y * 0.12f);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var style = NextKo();
            var glow = KoGlow[(int)style];

            KoPop(at, glow, 1.2f, 24, 0.6f);
            KoPop(at, Color.white, 0.6f, 12, 0.9f);
            if (!calm) ScreenFlash(Color.Lerp(glow, Color.white, 0.5f), 0.2f, 7);

            float size = Mathf.Lerp(1.1f, 0.85f, Mathf.Abs(dir.y)); // (up and down there's less room)
            KoSolidBurst(style, root0, ang, KoBackTurn, size * 0.95f, KoPace, lowFx, default);
            if (!calm) KoSolidBurst(style, root0, ang, KoFrontTurn, size * 0.5f, KoPace * 1.5f, true, default);
            KoCone(root0, ang, Color.Lerp(col, Color.white, 0.12f), size);
            KoHoop(root0, ang, Color.Lerp(col, Color.white, 0.55f), 0, 18, 1.0f, 1.15f);
            KoHoop(root0, ang, col, 3, 22, 1.75f, 0.95f);
            if (!lowFx) KoHoop(root0, ang, Color.Lerp(glow, Color.white, 0.25f), 6, 24, 2.4f, 0.7f);
            return true;
        }

        // How fast a splash plays against how it was made (84 frames): out and gone in about half a second, so nobody still fighting
        // is hidden behind it for long.
        const float KoPace = 2.4f;

        // How far the two fans are turned out of the screen's plane, in degrees: away behind the stage, and at the camera.
        const float KoBackTurn = -33, KoFrontTurn = 24;

        // One solid burst out of `root0` (KO layer units) along `ang`, turned `turn` degrees toward the camera, played `rate`
        // times as fast.
        void KoSolidBurst(KoBurst3D.Style style, Vector2 root0, float ang, float turn, float size, float rate, bool lite, Color tint)
        {
            var rot = Quaternion.Euler(0, 0, ang) * Quaternion.AngleAxis(turn, Vector3.up);
            var burst = new KoBurst3D(style, UnityEngine.Random.Range(0, 1 << 20), Quaternion.Inverse(rot) * Vector3.down, lite, tint);
            var mesh = new Mesh { name = "ko " + style, indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            var mat = new Material(ko3dShader) { renderQueue = 3099 }; // over the world, under the flashes
            var go = KoObject(mesh, mat, root0, rot);
            go.transform.localScale = Vector3.one * size;
            int beat = 0;
            var fx = new Fx
            {
                go = go, mat = mat, life = KoBurst3D.Life / rate, ownedMesh = mesh, update = (x, t) =>
                {
                    if (x.age * rate > 16 && beat++ % 2 == (rate > KoPace ? 1 : 0)) return; // once it's out, drawn on twos, the two fans in turn
                    burst.Build(x.age * rate);
                    mesh.Clear();
                    mesh.SetVertices(burst.verts);
                    mesh.SetNormals(burst.normals);
                    mesh.SetUVs(0, burst.hull);
                    mesh.SetColors(burst.colors);
                    mesh.SetTriangles(burst.tris, 0);
                },
            };
            fx.update(fx, 0);
            live.Add(fx);
        }

        GameObject KoObject(Mesh mesh, Material mat, Vector2 at, Quaternion rot)
        {
            var go = new GameObject(mesh.name);
            go.layer = koLayer.gameObject.layer;
            go.transform.SetParent(koLayer, false);
            go.transform.localPosition = at;
            go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        static Shader koGlowShader;
        static Mesh koConeMesh, koHoopMesh;
        static readonly int KoStreakId = Shader.PropertyToID("_Streak"), KoAgeId = Shader.PropertyToID("_Age");

        Fx KoLight(Mesh mesh, Vector2 at, Quaternion rot, float streak, float life, System.Action<Fx, float> update)
        {
            if (koGlowShader == null) koGlowShader = Shader.Find("BrawlCircuit/KoGlow");
            if (koGlowShader == null) return null;
            var mat = new Material(koGlowShader) { renderQueue = 3098 };
            mat.SetFloat(KoStreakId, streak);
            var fx = new Fx { go = KoObject(mesh, mat, at, rot), mat = mat, life = life, update = update };
            fx.update(fx, 0);
            live.Add(fx);
            return fx;
        }

        // A soft flash where they went out.
        void KoPop(Vector2 at, Color c, float size, float life, float alpha)
        {
            var fx = KoLight(GlowDiscMesh(), at, Quaternion.identity, 0, life, (x, t) =>
            {
                x.go.transform.localScale = Vector3.one * (size * (t < 0.12f ? 0.4f + 5 * t : 1 + (t - 0.12f) * 0.35f));
                x.mat.SetColor("_Color", new Color(c.r, c.g, c.b, alpha * (1 - t) * (1 - t)));
            });
            if (fx != null) fx.mat.renderQueue = 3101; // (over the solid burst)
        }

        // The cone of light: open to the way they came, its far side behind the stage and its near side in front.
        void KoCone(Vector2 at, float ang, Color c, float size)
        {
            if (koConeMesh == null) koConeMesh = Lathe("ko cone", 44, new[] { (0f, 0.10f, 0f), (0.05f, 0.13f, 1f), (0.3f, 0.26f, 0.62f), (0.6f, 0.42f, 0.28f), (1f, 0.62f, 0f) });
            KoLight(koConeMesh, at, Quaternion.Euler(0, 0, ang), 0.85f, 26, (fx, t) =>
            {
                float grow = 1 - Mathf.Pow(1 - Mathf.Clamp01(fx.age / 11), 3);
                fx.go.transform.localScale = new Vector3(2.7f * grow, 0.55f + 0.65f * grow, 0.55f + 0.65f * grow) * size;
                fx.mat.SetFloat(KoAgeId, fx.age);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.42f * Mathf.Pow(1 - t, 1.6f)));
            });
        }

        // A hoop round the way they came, opening as it runs `reach` back along it: half of it passes behind the stage.
        void KoHoop(Vector2 at, float ang, Color c, float delay, float life, float reach, float radius)
        {
            if (koHoopMesh == null) koHoopMesh = Lathe("ko hoop", 64, new[] { (-0.05f, 1.03f, 0f), (0f, 1f, 1f), (0.05f, 0.95f, 0.55f), (0.22f, 0.8f, 0f) });
            var rot = Quaternion.Euler(0, 0, ang) * Quaternion.AngleAxis(-9, Vector3.up);
            var along = (Vector2)(Quaternion.Euler(0, 0, ang) * Vector3.right);
            KoLight(koHoopMesh, at, rot, 0, life + delay, (fx, _) =>
            {
                float t = Mathf.Clamp01((fx.age - delay) / life), go = 1 - (1 - t) * (1 - t);
                fx.go.transform.localPosition = at + along * (0.15f + reach * go);
                fx.go.transform.localScale = Vector3.one * (radius * (0.15f + 0.85f * go));
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, t <= 0 ? 0 : 0.95f * (1 - t * t)));
            });
        }

        // A surface turned round the x axis through (x, radius, alpha) points; uv: along it 0..1, round it 0..1.
        static Mesh Lathe(string name, int n, (float x, float r, float a)[] line)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < line.Length; i++)
                for (int k = 0; k <= n; k++)
                {
                    float a = k * Mathf.PI * 2 / n;
                    v.Add(new Vector3(line[i].x, Mathf.Cos(a) * line[i].r, Mathf.Sin(a) * line[i].r));
                    c.Add(new Color(1, 1, 1, line[i].a));
                    uv.Add(new Vector2(i / (line.Length - 1f), k / (float)n));
                    if (i == 0 || k == n) continue;
                    int b = (i - 1) * (n + 1) + k, d = b + n + 1;
                    t.AddRange(new[] { b, d, b + 1, b + 1, d, d + 1 });
                }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
