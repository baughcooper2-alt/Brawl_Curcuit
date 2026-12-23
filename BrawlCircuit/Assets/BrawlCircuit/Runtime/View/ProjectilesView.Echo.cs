using UnityEngine;
using BrawlCircuit.Sim;

namespace BrawlCircuit.View
{
    // Echo's shots, all of them sound (visual "echo..."):
    //   * "echodisc": his sonar disc, a see-through purple disc spinning on its edge to the camera
    //   * "echobeam": a run of rings along the flight, his resonance beam
    //   * "echoring": one ring of the barrage; "echowall": a tall wall of sound sweeping out from him
    public partial class ProjectilesView
    {
        static readonly Color EchoCore = new Color(0.86f, 0.62f, 1f, 0.9f);

        static bool EchoShot(string visual) => visual != null && visual.StartsWith("echo");

        static Transform EchoPart(Transform t, Mesh mesh, Material mat, Vector3 at, Vector3 size, Quaternion turn)
        {
            var go = new GameObject("part");
            go.transform.SetParent(t, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        void MakeEchoShot(Entry e, Projectile p)
        {
            var c = e.color;
            var glow = Mats.Unlit(new Color(c.r, c.g, c.b, 0.3f), true);
            if (EffectsView.FancyRing(0.2f, EchoCore, out var ring, out e.core)) EffectsView.FancyRing(0.34f, c, out _, out e.halo); // (drawn as the fight's effects: EffectsView.Fancy.cs)
            else
            {
                ring = RingMesh();
                e.core = Mats.Unlit(EchoCore, true);
                e.halo = Mats.Unlit(new Color(c.r, c.g, c.b, 0.55f), true);
            }
            e.model = new GameObject("sound").transform;
            e.model.SetParent(e.go.transform, false);
            float r = e.r;
            switch (e.visual)
            {
                case "echodisc":
                    EchoPart(e.model, EffectsView.DiscMesh(), glow, Vector3.zero, Vector3.one * r * 1.3f, Quaternion.identity);
                    EchoPart(e.model, ring, e.halo, new Vector3(0, 0, -0.1f), Vector3.one * r * 1.35f, Quaternion.identity);
                    EchoPart(e.model, ring, e.core, new Vector3(r * 0.25f, 0, -0.15f), Vector3.one * r * 0.6f, Quaternion.identity); // (off centre, so its spin shows)
                    break;
                case "echobeam":
                    for (int i = 0; i < 6; i++)
                        EchoPart(e.model, ring, i % 2 == 0 ? e.core : e.halo, new Vector3(-p.facing * i * r * 0.9f, 0, i * 0.05f), new Vector3(r * 0.45f, r * (1.25f - 0.12f * i), 1), Quaternion.identity);
                    EchoPart(e.model, EffectsView.GlowDiscMesh(), glow, new Vector3(-p.facing * r * 1.8f, 0, 0.4f), new Vector3(r * 4.2f, r * 1.3f, 1), Quaternion.identity);
                    break;
                case "echowall":
                    for (int i = 0; i < 3; i++)
                        EchoPart(e.model, ring, i == 0 ? e.core : e.halo, new Vector3(-p.facing * i * r * 0.28f, 0, i * 0.05f), new Vector3(r * 0.32f, r * (1.35f - 0.18f * i), 1), Quaternion.identity);
                    EchoPart(e.model, EffectsView.GlowDiscMesh(), glow, new Vector3(0, 0, 0.4f), new Vector3(r * 0.9f, r * 1.5f, 1), Quaternion.identity);
                    break;
                default:
                    EchoPart(e.model, ring, e.core, Vector3.zero, new Vector3(r * 0.6f, r * 1.2f, 1), Quaternion.identity);
                    EchoPart(e.model, ring, e.halo, new Vector3(-p.facing * r * 0.5f, 0, 0.05f), new Vector3(r * 0.5f, r, 1), Quaternion.identity);
                    break;
            }
        }

        void MoveEchoShot(Entry e, Projectile p, ProjectileDef pd, float x, float y, float time)
        {
            e.go.transform.localPosition = new Vector3(x, y, -1.5f);
            float fade = Mathf.Clamp01(p.life / 6f);
            if (e.visual == "echodisc") e.model.localRotation = Quaternion.Euler(0, 0, -p.facing * time * 900);
            else e.model.localScale = new Vector3(1, 1 + 0.1f * Mathf.Sin(time * 40 + p.uid), 1);
            e.core.SetColor("_Color", new Color(EchoCore.r, EchoCore.g, EchoCore.b, 0.9f * fade));
            e.halo.SetColor("_Color", new Color(e.color.r, e.color.g, e.color.b, 0.75f * fade));
        }
    }
}
