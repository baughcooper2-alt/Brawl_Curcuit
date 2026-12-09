// More layers for a hit mark (EffectsView's part), from Smash Ultimate's slow-motion hits:
//   * ShockCones: on a strong launch, two rings squashed into ellipses across the launch, sweeping out from the one hit the way
//     they fly, one after the other (the "shockwave behind the character");
//   * IceMark: an ice hit's own mark: crystal shards breaking off along the blow, deep blue ice streaks, a white glint and a
//     warm orange star at its heart (the warm against the cold makes it pop).
// Presentation only.
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        void ShockCones(float x, float y, Vector2 dir, float body, float k, Color c)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, r = body * (0.32f + 0.22f * k);
            var d = new Vector3(dir.x, dir.y, 0).normalized;
            for (int i = 0; i < 2; i++)
            {
                float rr = r * (i == 0 ? 1 : 0.8f), life = 9 + 3 * k;
                var col = i == 0 ? Color.white : Color.Lerp(c, Color.white, 0.35f);
                Later(i * 2, () => MeshFx(RingMesh(), col, false, life, (fx, t) =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    fx.go.transform.localPosition = new Vector3(x, y, -3.62f) + d * body * (0.1f + 0.55f * e);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                    float s = rr * (0.35f + 0.65f * e);
                    fx.go.transform.localScale = new Vector3(s * 0.32f, s, 1);
                    fx.mat.SetColor("_Color", new Color(col.r, col.g, col.b, 0.95f * (1 - t * t)));
                }));
            }
        }

        void IceMark(float x, float y, Vector2 dir, float body, float k, float u, float amount, float size)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((5 + 8 * k) * amount));
            IceShards(x, y, n, dir, 1.1f, (1.3f + 1.6f * k) * u, body * 0.09f * size, 18 + 10 * k);
            for (int i = 0; i < Mathf.Max(1, Mathf.RoundToInt(3 * amount)); i++)
            {
                var sd = (Vector2)(Quaternion.Euler(0, 0, Random.Range(-35f, 35f)) * dir);
                Streak(x, y, sd, body * (0.45f + 0.45f * k) * size, 1.6f * u * size, IceDeep, 8 + 3 * k, false);
            }
            Twinkle(x, y, body * (0.28f + 0.2f * k) * size, new Color(1f, 0.72f, 0.28f), 6, Random.Range(0f, 45f), -3.5f);
            IceGlint(x, y, body * (0.18f + 0.18f * k) * size);
            for (int i = 0; i < Mathf.RoundToInt(4 * amount); i++)
                IceFleck(x, y, Random.insideUnitCircle * (1.2f + k) * u, body * 0.03f, Random.Range(12f, 20f));
        }
    }
}
