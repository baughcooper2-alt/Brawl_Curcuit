// The anime hit effects' flat shapes (EffectsView.Anime.cs): hard-edged bands of colour like a painted cel, never a gradient:
// an outline, a body and a hot middle, eaten away by torn holes (each hole outlined too) as they go instead of fading.
// Each vertex's uv: x how deep inside the shape it is (0 the outline .. 1 the middle), y how far along it (0 tail .. 1 head),
// z, w the shape's own coordinates (for the noise). Edges are smoothed over one pixel, whatever the size on screen.
Shader "BrawlCircuit/AnimeFx"
{
    Properties
    {
        _Rim ("Outline", Color) = (1,0.2,0.4,1)
        _Body ("Body", Color) = (1,0.8,0.3,1)
        _Core ("Middle", Color) = (1,1,1,1)
        _Bands ("Where the body and the middle start", Vector) = (0.14,0.4,0,0)
        _Erode ("Eaten away 0..1", Float) = 0
        _Wipe ("Wiped from the tail 0..1", Float) = 0
        _Grain ("How big the holes are (noise frequency)", Float) = 3
        _Seed ("Seed", Float) = 0
        _Alpha ("Opacity", Float) = 1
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
            float4 _Rim, _Body, _Core, _Bands;
            float _Erode, _Wipe, _Grain, _Seed, _Alpha;
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float hash (float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float noise (float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            // past `at`, over one pixel
            float cut (float v, float at) { float w = max(fwidth(v), 1e-4); return saturate((v - at) / w + 0.5); }

            fixed4 frag (v2f i) : SV_Target
            {
                float d = i.uv.x;
                float2 q = i.uv.zw * _Grain + _Seed * 17.3;
                float n = noise(q) * 0.68 + noise(q * 2.3 + 4.1) * 0.32;
                // how far from being eaten: the noise against the clock, and the tail going before the head
                float left = min((n - _Erode * 1.25 + 0.22) * 1.7, (i.uv.y - _Wipe * 1.3 + 0.22 + (n - 0.5) * 0.35) * 2.2);
                float e = _Erode + _Wipe > 0.001 ? min(d, left) : d;
                float a = cut(e, 0.004) * saturate(_Alpha);
                float3 c = lerp(_Rim.rgb, _Body.rgb, cut(e, _Bands.x));
                c = lerp(c, _Core.rgb, cut(min(d, e * 1.4), _Bands.y));
                return fixed4(c * a, a);
            }
            ENDCG
        }
    }
}
