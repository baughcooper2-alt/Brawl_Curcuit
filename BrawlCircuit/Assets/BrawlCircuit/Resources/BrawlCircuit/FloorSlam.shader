// Falling flat on the floor (EffectsView.FloorSlam), as in Smash Ultimate: a sharp burst standing on the floor where they
// landed, its bottom flat along it, everything shooting up and out from there. Its beats are counted in 20ths of its life:
//   * frames 0-2: a tall pink crown of sharp spikes in the middle, a bigger yellow burst fanning out behind and round it
//     (sharp points, the edges between them curving in);
//   * the yellow grows, comes away from the middle as it flies out, then breaks into smaller pieces that shrink and go;
//   * as it does the pink squashes down into a wide, low blast, its points angled up and out the way each side is going,
//     and quickly turns cyan (lighter inside, a little darker at its edges); a smaller mint-green crown follows the same
//     way under it, and a small white sliver flat along the floor reaches a little further than the rest;
//   * then it all shrinks, thins and fades away.
// Drawn on a quad whose bottom edge is the floor: p.x across (-_QuadW.._QuadW), p.y up from the floor (0.._QuadH), in units
// of the burst's size. _T 0..1 over its life, _Seed its spikes, _Dir the way they were sliding (-1, 0, 1: it leans that way).
Shader "BrawlCircuit/FloorSlam"
{
    Properties
    {
        _T ("Life", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _Dir ("Slide", Range(-1,1)) = 0
        _QuadW ("Quad half-width", Float) = 2.4
        _QuadH ("Quad height", Float) = 1.9
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _T, _Seed, _Dir, _QuadW, _QuadH;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // CORE BEGIN
            float Hash1(float n) { return frac(sin(n * 127.1) * 43758.5453); }

            // A crown of seven sharp spikes standing on the floor across -w..w, up to h tall, broad at the base with their
            // sides curving in (pow k), leaning out by lean (sideways per unit up, more toward the ends), on a band a third
            // as tall; edgeK 0: the middle ones tallest, 1: the outer ones; thin < 1 narrows them. How far inside it p is
            // (> 0 inside, in units up).
            float Crown(float2 p, float w, float h, float lean, float seed, float edgeK, float k, float thin)
            {
                float best = -9.0;
                for (int i = 0; i < 7; i++)
                {
                    float fi = float(i);
                    float u0 = (fi + 0.5) / 7.0 * 2.0 - 1.0 + (Hash1(fi * 3.7 + seed) - 0.5) * 0.16;
                    float xi = u0 * w;
                    float hi = h * (0.4 + 0.6 * Hash1(fi * 7.3 + seed)) * lerp(1.0 - 0.45 * u0 * u0, 0.45 + 0.75 * pow(abs(u0), 1.5), edgeK);
                    float wi = w / 7.0 * 2.1 * thin;
                    float xx = p.x - xi - lean * u0 * p.y;
                    float s = saturate(1.0 - abs(xx) / wi);
                    best = max(best, hi * pow(s, k) - p.y);
                }
                float hb = h * 0.3 * thin;
                float band = hb * saturate(1.0 - pow(abs(p.x) / (w * 1.02), 3.0)) - p.y;
                return max(best, band);
            }

            // The yellow burst: nine uneven sharp spikes fanning up from the floor point (longer toward straight up), broad, their
            // sides curving in. How far inside p is; idx: which spike, rel: how far out along it (0 middle, 1 its edge).
            float Fan(float2 p, float scale, float sharp, float seed, out float idx, out float rel)
            {
                float r = length(p);
                float th = atan2(p.y, p.x);
                float sec = th / 3.14159 * 9.0 + (Hash1(seed * 1.9) - 0.5) * 0.8;
                idx = floor(sec);
                float tri = 1.0 - abs(frac(sec) - 0.5) * 2.0;
                float L = 0.3 + 0.7 * Hash1(idx + seed);
                float R = scale * (0.36 + 0.8 * L * pow(tri, sharp)) * lerp(0.55, 1.0, sin(clamp(th, 0.0, 3.14159)));
                rel = r / max(R, 0.001);
                return R - r;
            }

            // premultiplied colour c with coverage a, put over what's below
            float4 Over(float4 below, float3 c, float a)
            {
                return float4(below.rgb * (1.0 - a) + c * a, below.a + a * (1.0 - below.a));
            }

            float4 Slam(float2 p)
            {
                float f = _T * 20.0;
                if (p.y < 0.0) return float4(0.0, 0.0, 0.0, 0.0);
                float4 o = float4(0.0, 0.0, 0.0, 0.0);

                // the yellow burst: grows, comes away from the middle, breaks up into shrinking pieces
                float ys = lerp(1.05, 1.6, 1.0 - pow(1.0 - saturate(f / 2.5), 2.0)) + 0.25 * saturate((f - 2.5) / 5.0);
                float yIdx;
                float yRel;
                float yIn = Fan(p, ys, lerp(0.75, 2.2, saturate((f - 1.0) / 5.0)), _Seed, yIdx, yRel);
                float cut = saturate((f - 2.2) / 3.0) * 0.75;
                float pieces = frac(yRel * 2.4 - f * 0.25 + Hash1(yIdx * 5.1 + _Seed) * 0.6);
                float gap = smoothstep(3.2, 6.0, f) * 0.55;
                float yA = smoothstep(0.0, 0.015, yIn) * step(cut, yRel) * step(gap, pieces) * (1.0 - smoothstep(4.5, 7.0, f));
                float3 yC = lerp(float3(1.0, 0.86, 0.2), float3(1.0, 0.98, 0.7), saturate(1.0 - yRel) * 0.75 + 0.15);
                o = Over(o, yC, yA);

                // the pink crown squashing into the wide cyan blast
                float a6 = smoothstep(2.5, 6.5, f);
                float w = lerp(0.34, 1.5, a6) + 0.3 * saturate((f - 6.5) / 10.0);
                float h = lerp(lerp(1.35, 0.75, saturate(f / 2.5)), 0.95, a6) * (1.0 - smoothstep(10.0, 20.0, f) * 0.75);
                float lean = 1.1 * smoothstep(2.5, 6.5, f);
                float thin = 1.0 - 0.55 * smoothstep(9.0, 20.0, f);
                float k = lerp(1.15, 2.0, smoothstep(5.0, 19.0, f));
                float2 q = float2(p.x - _Dir * 0.12 * w, p.y);
                float cIn = Crown(q, w, h, lean, _Seed * 1.3 + 2.0, smoothstep(3.0, 6.0, f), k, thin);
                float inner = smoothstep(0.0, 0.22 * max(h, 0.05), cIn);
                float3 pink = lerp(float3(1.0, 0.3, 0.58), float3(1.0, 0.7, 0.86), inner);
                float3 violet = lerp(float3(0.72, 0.32, 1.0), float3(0.88, 0.68, 1.0), inner);
                float3 cyan = lerp(float3(0.1, 0.7, 0.95), float3(0.64, 0.97, 1.0), inner);
                float3 cC = lerp(lerp(pink, violet, smoothstep(2.6, 3.8, f)), cyan, smoothstep(3.6, 5.2, f));
                float cA = smoothstep(0.0, 0.015, cIn) * (1.0 - smoothstep(13.0, 20.0, f));
                o = Over(o, cC, cA);

                // the smaller mint-green crown under it, a beat later
                float mIn = Crown(float2(q.x - 0.15 * w, q.y), w * 0.7, h * 0.66, lean * 1.1, _Seed * 2.9 + 7.0, 0.6, k, thin);
                float mInner = smoothstep(0.0, 0.14 * max(h, 0.05), mIn);
                float3 mC = lerp(float3(0.36, 0.92, 0.3), float3(0.72, 1.0, 0.62), mInner);
                float mA = smoothstep(0.0, 0.015, mIn) * smoothstep(2.6, 3.8, f) * (1.0 - smoothstep(11.0, 18.5, f));
                o = Over(o, mC, mA);

                // the white sliver flat along the floor, reaching a little further than the rest
                float ww = w * 1.15 + 0.08;
                float wh = (0.08 + 0.05 * (1.0 - a6)) * thin;
                float wTop = wh * pow(saturate(1.0 - (q.x / ww) * (q.x / ww)), 1.6);
                float wA = smoothstep(0.0, 0.01, wTop - p.y) * smoothstep(1.8, 3.0, f) * (1.0 - smoothstep(9.0, 16.0, f));
                o = Over(o, float3(1.0, 1.0, 1.0), wA);

                // the flash on the moment of impact
                float fl = exp(-dot(p, p) / 0.04) * (1.0 - smoothstep(0.0, 1.5, f)) * 0.6;
                o.rgb += float3(1.0, 1.0, 1.0) * fl;
                o.a = saturate(o.a + fl * 0.6);
                return o;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Slam(float2((i.uv.x * 2.0 - 1.0) * _QuadW, i.uv.y * _QuadH));
            }
            ENDCG
        }
    }
}
