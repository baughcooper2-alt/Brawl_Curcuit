// Finn's water (EffectsView.Finn.cs): cartoon water in three flat tones with foam running through it, unlit so it reads the same on
// every stage. Used on a wave, a jet, a funnel and a puddle. uv.x runs round or across the piece, uv.y along the way the water goes
// (0 where it starts, 1 where it ends: the crest, the tip, the rim).
Shader "BrawlCircuit/SeaWater"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.02,0.20,0.72,0.9)
        _Mid ("Mid", Color) = (0.08,0.55,1,0.85)
        _Foam ("Foam", Color) = (0.90,0.99,1,1)
        _Tile ("Pattern size across / along", Vector) = (3,2,0,0)
        _Flow ("Flow along / round", Vector) = (1,0,0,0)
        _Crest ("Solid foam from (uv.y)", Float) = 0.86
        _Lines ("Foam lines through it", Range(0,1)) = 0.6
        _From ("Gone up to (uv.y)", Float) = -1
        _To ("Gone from (uv.y)", Float) = 2
        _Fade ("Fade", Range(0,1)) = 1
        _Disc ("A puddle: rings from the middle", Float) = 0
        _T ("Time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Deep, _Mid, _Foam;
            float4 _Tile, _Flow;
            float _Crest, _Lines, _From, _To, _Fade, _Disc, _T;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; };
            v2f vert (appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = i.texcoord.xy;
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(i.vertex);
                return o;
            }
            float hash(float2 p) { p = frac(p * float2(0.3183, 0.3679) + 0.1); p *= 17; return frac(p.x * p.y * (p.x + p.y)); }
            // round x: `period` cells, so it meets itself
            float noise(float2 p, float period)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float x0 = fmod(i.x + period * 64, period), x1 = fmod(i.x + 1 + period * 64, period);
                return lerp(lerp(hash(float2(x0, i.y)), hash(float2(x1, i.y)), f.x), lerp(hash(float2(x0, i.y + 1)), hash(float2(x1, i.y + 1)), f.x), f.y);
            }
            float step2(float e, float x) { float w = fwidth(x) + 0.004; return smoothstep(e - w, e + w, x); }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                if (_Disc > 0.5)
                {
                    float2 d = uv * 2 - 1;
                    float r = length(d), a = atan2(d.y, d.x) / 6.28318 + 0.5;
                    float wob = noise(float2(a * 7, _T * 0.35), 7) * 0.13 + noise(float2(a * 13, _T * 0.6 + 9), 13) * 0.06; // an uneven edge that keeps moving
                    float edge = 0.98 - wob;
                    clip(edge - r);
                    float k = r / edge, ring = frac(r * 2.6 - _T * 0.55 + wob);
                    float lines = step2(0.80, ring) * step2(0.45, noise(float2(a * 9 + _T * 0.2, r * 5), 9)) * smoothstep(0.95, 0.5, k) * _Lines;
                    fixed4 c = lerp(_Deep, _Mid, step2(0.52, k + wob));
                    c = lerp(c, _Foam, max(step2(0.90, k), lines * 0.75));
                    float2 g = d - float2(-0.30, 0.34); // the light on it
                    c = lerp(c, fixed4(1, 1, 1, 1), 0.85 * step2(-0.10, -length(g * float2(1, 2.4))));
                    c.a *= _Fade;
                    return c;
                }
                float2 q = float2(uv.x * _Tile.x + _Flow.y * _T, uv.y * _Tile.y - _Flow.x * _T);
                float n = noise(q, _Tile.x) * 0.62 + noise(q * float2(2, 2.3) + 7.3, _Tile.x * 2) * 0.38;
                float rag = (noise(float2(uv.x * _Tile.x * 2 + 3, _T * 3), _Tile.x * 2) - 0.5) * 0.16;
                clip(uv.y - _From + rag);
                clip(_To + rag - uv.y);
                float face = abs(dot(normalize(i.n), normalize(i.v)));
                float tone = uv.y * 0.55 + n * 0.55 + (1 - face) * 0.25;
                fixed4 c = lerp(_Deep, _Mid, step2(0.52, tone));
                c = lerp(c, lerp(_Mid, _Foam, 0.5), step2(0.80, tone) * 0.7);
                float foam = max(step2(_Crest, uv.y + (n - 0.5) * 0.28), step2(0.70, n) * _Lines);
                foam = max(foam, step2(_To - 0.10, uv.y + rag) * step(_To, 1.5));
                foam = max(foam, step2(0.80, 1 - face) * 0.65);
                c = lerp(c, _Foam, foam);
                c.a *= _Fade;
                return c;
            }
            ENDCG
        }
    }
}
