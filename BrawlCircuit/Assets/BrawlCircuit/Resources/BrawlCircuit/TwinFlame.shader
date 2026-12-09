// Cuphead's charge shot (ProjectilesView: his down smash): two orange flames shooting forward side by side, each a comet
// with its round head at the front and its tail sweeping back and across the other's (so together they cross like a
// twist of flame), white at the front of the inside, fading to orange and darker orange at the edges, a soft glow round
// them. _Twin 0: only one of them (a half-charged shot: the flame just missing its pair). Drawn on a quad along its
// flight: p.x -1 (the tails) to 1 (the front), p.y -1..1. _T: time (frames) for the flicker, _Seed its tongues.
Shader "BrawlCircuit/TwinFlame"
{
    Properties
    {
        _Twin ("Both flames", Range(0,1)) = 1
        _Core ("Core", Color) = (1,0.98,0.85,1)
        _Body ("Body", Color) = (1,0.6,0.12,1)
        _Edge ("Edge", Color) = (0.85,0.28,0.04,1)
        _T ("Time", Float) = 0
        _Seed ("Seed", Float) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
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
            float4 _Core, _Body, _Edge;
            float _Twin, _T, _Seed, _Alpha;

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

            // one flame (s: +1 the upper, -1 the lower): how far inside (> 0), its rim fraction (0 middle, 1 edge) and how
            // near the front (1) it is
            float3 Flame(float2 p, float s)
            {
                const float hx = 0.62;
                float t = saturate((hx - p.x) / (hx + 1.0)); // 0 at the head, 1 at the tail's end
                float yc = s * (0.3 - 1.05 * t + 0.28 * t * t);
                float tph = frac(p.x * 2.6 + _T * 0.3 + s * 0.31 + Hash1(_Seed + s) * 2.0);
                float tongue = pow(1.0 - abs(tph * 2.0 - 1.0), 2.0);
                float hw = 0.3 * pow(1.0 - t, 0.85) * (0.8 + 0.32 * tongue);
                float body = lerp(-9.0, hw - abs(p.y - yc), step(p.x, hx));
                float2 hc = float2(hx, s * 0.3);
                float headD = length((p - hc) * float2(0.85, 1.0));
                float head = 0.3 - headD;
                float ins = max(body, head);
                float rim = p.x > hx ? saturate(headD / 0.3) : saturate(abs(p.y - yc) / max(hw, 0.02));
                return float3(ins, rim, 1.0 - t);
            }

            float4 Twin(float2 p)
            {
                float3 a = Flame(p, 1.0);
                float3 b = Flame(p, -1.0);
                b.x = lerp(-9.0, b.x, step(0.5, _Twin));
                float3 f = a.x >= b.x ? a : b;
                float aa = max(fwidth(f.x) * 1.1, 0.008);
                float shape = smoothstep(-aa, aa, f.x);
                float coreK = (1.0 - smoothstep(0.25, 0.65, f.y)) * smoothstep(0.35, 0.9, f.z);
                float3 c = lerp(_Body.rgb, _Edge.rgb, smoothstep(0.6, 1.0, f.y));
                c = lerp(c, _Core.rgb, coreK);
                float glow = exp(-max(-f.x, 0.0) / 0.1) * (1.0 - shape) * 0.5;
                float3 rgb = c * shape + _Body.rgb * glow;
                float al = saturate(shape + glow * 0.5);
                return float4(rgb, al) * _Alpha;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Twin(i.uv * 2.0 - 1.0);
            }
            ENDCG
        }
    }
}
