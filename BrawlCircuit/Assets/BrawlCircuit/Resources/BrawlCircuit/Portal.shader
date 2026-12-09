// Rick's portal (as in the show): a swirling green oval with a pale, glowing
// centre, a darker green rim and a wobbly, splattered edge. Fully procedural,
// drawn on a quad; _Open (0..1) grows it open and shrinks it shut.
Shader "BrawlCircuit/Portal"
{
    Properties
    {
        _Open ("Open", Range(0, 1)) = 1
        _Seed ("Seed", Float) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Open, _Seed, _Alpha;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float noise (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y + _Seed;
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                float a = atan2(p.y, p.x);
                // Wobbly, bubbling outline.
                // (noise is sampled on the unit circle, so there's no seam where the angle wraps)
                float2 dir = float2(cos(a), sin(a));
                float edge = 0.8 + 0.025 * sin(a * 5 + t * 5) + 0.02 * sin(a * 11 - t * 7)
                           + 0.11 * (noise(dir * 2.2 + float2(t * 2.5, 9)) - 0.5);
                edge *= _Open;
                // Splatter: a few blobs flung just outside the rim.
                float drops = 0;
                for (int k = 0; k < 7; k++)
                {
                    float ang = k * 0.8976 + _Seed * 3 + sin(t * 0.7 + k) * 0.25;
                    float dist = (0.9 + 0.07 * sin(t * 3 + k * 2.1)) * _Open;
                    float2 c = float2(cos(ang), sin(ang)) * dist;
                    float rad = (0.035 + 0.025 * frac(k * 0.618 + _Seed)) * _Open;
                    drops = max(drops, 1 - smoothstep(rad * 0.7, rad, length(p - c)));
                }
                float inside = 1 - smoothstep(edge - 0.02, edge + 0.01, r);
                float mask = max(inside, drops);
                if (mask <= 0.001) discard;

                // Swirl: streaks spiralling in to the centre.
                float rn = r / max(edge, 0.001);
                float sw = a * 3 + rn * 9 - t * 6;
                float streak = 0.55 * (0.5 + 0.5 * sin(sw * 3 + 1.7 + 2 * sin(rn * 7 - t * 2))) + 0.45 * (0.5 + 0.5 * sin(sw * 2));
                fixed3 rim = fixed3(0.16, 0.55, 0.12);
                fixed3 mid = fixed3(0.45, 0.9, 0.2);
                fixed3 hot = fixed3(0.82, 1.0, 0.55);
                fixed3 core = fixed3(0.95, 1.0, 0.82);
                fixed3 col = lerp(core, hot, smoothstep(0.0, 0.35, rn));
                col = lerp(col, mid, smoothstep(0.3, 0.8, rn));
                float band = smoothstep(0.08, 0.4, rn) * (1 - smoothstep(0.78, 0.92, rn));
                col = lerp(col, hot, smoothstep(0.55, 0.85, streak) * 0.8 * band);
                col = lerp(col, mid * 0.72, smoothstep(0.45, 0.15, streak) * 0.6 * band);
                // Dark green ring just inside the edge, and the splatter drops.
                col = lerp(col, rim, smoothstep(0.82, 0.95, rn) * inside);
                col = lerp(col, mid * 0.85, drops * (1 - inside));
                return fixed4(col, mask * _Alpha);
            }
            ENDCG
        }
    }
}
