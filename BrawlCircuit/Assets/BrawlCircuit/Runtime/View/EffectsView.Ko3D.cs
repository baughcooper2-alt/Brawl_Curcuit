// The KO in 3D: one of six solid bursts (KoBurst3D: lightning, a torn hole, fire, ice, water, broken blocks) thrown back
// into the screen from where the fighter left it, on the KO layer. They come round in a shuffled order, so every six KOs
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

        // at: the KO point on the KO layer; back: the way they came. False without the shader.
        bool Ko3D(Vector2 at, Vector2 back, float halfW)
        {
            if (ko3dShader == null) ko3dShader = Shader.Find("BrawlCircuit/KoSolid");
            if (ko3dShader == null) return false;
            // into the screen from the edge they crossed, leaning the way they came
            var into = Vector2.zero;
            if (Mathf.Abs(at.x) > halfW - 0.2f) into.x = -Mathf.Sign(at.x);
            if (Mathf.Abs(at.y) > 0.8f) into.y = -Mathf.Sign(at.y);
            var dir = back + into.normalized * 1.4f;
            dir = dir.sqrMagnitude < 0.01f ? back : dir.normalized;
            // from the very edge, so its root is off the screen
            var root0 = at + new Vector2(into.x == 0 ? 0 : -into.x * 0.12f, into.y == 0 ? 0 : -into.y * 0.12f);
            float ang = Mathf.Atan2(dir.y, dir.x);
            var style = NextKo();
            var glow = KoGlow[(int)style];

            KoFlash(at, glow, 1.2f, 26, true, 0.4f);
            KoFlash(at, Color.white, 0.42f, 12, true, 0.9f);
            KoRing(at, Color.Lerp(glow, Color.white, 0.5f), 0.7f, 16);
            KoRing(at, glow, 1.15f, 26);
            ScreenFlash(Color.Lerp(glow, Color.white, 0.5f), 0.2f, 7);

            var down = new Vector3(-Mathf.Sin(ang), -Mathf.Cos(ang), 0); // the world's down, in the burst's own turn
            var burst = new KoBurst3D(style, UnityEngine.Random.Range(0, 1 << 20), down, lowFx);
            var mesh = new Mesh { name = "ko " + KoBurst3D.Names[(int)style], indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            var mat = new Material(ko3dShader) { renderQueue = 3099 }; // over the world, under the flashes
            var go = new GameObject(mesh.name);
            go.layer = koLayer.gameObject.layer;
            go.transform.SetParent(koLayer, false);
            go.transform.localPosition = root0;
            go.transform.localRotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg);
            go.transform.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.85f, Mathf.Abs(dir.y)); // (up and down there's less room)
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var fx = new Fx
            {
                go = go, mat = mat, life = KoBurst3D.Life, ownedMesh = mesh, update = (x, t) =>
                {
                    burst.Build(x.age);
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
            return true;
        }
    }
}
