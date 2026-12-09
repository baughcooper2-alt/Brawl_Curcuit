// The results screen's victory stage, its floor (ResultsStage.cs): an endless dark slate plane ruled in a pale glowing grid
// (Smash 4's victory screen), worked out from the world position (no texture, no seams). The lines are anti-aliased by
// their own screen-space width and thin out with distance so they don't shimmer; the floor fades into the sky's horizon haze
// (VictorySky.shader) far off; a soft pool of light under the winners and a shadow under each of them (_Shadows: up to four
// feet, xyz, radius in w).
Shader "BrawlCircuit/VictoryGrid"
{
    Properties
    {
        _Base ("Floor", Color) = (0.20, 0.21, 0.30, 1)
        _Line ("Lines", Color) = (0.78, 0.84, 0.98, 1)
        _Haze ("Horizon haze", Color) = (1.00, 0.78, 0.70, 1)
        _Accent ("Winner's colour", Color) = (0.2, 0.75, 1, 1)
        _Cell ("Cell size", Float) = 30
        _Center ("Pool of light (xyz, radius)", Vector) = (0, 0, 0, 80)
        _Fog ("Fog near, far", Vector) = (300, 1400, 0, 0)
        _Flare ("The call's flare", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry-50" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Base, _Line, _Haze, _Accent;
            float _Cell, _Flare;
            float4 _Center, _Fog;
            float4 _Shadows[4];

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // 1 on a grid line `every` cells apart, `w` pixels wide, anti-aliased
            float grid (float2 p, float every, float w)
            {
                float2 q = p / every;
                float2 fw = max(fwidth(q), 1e-5);
                float2 g = abs(frac(q - 0.5) - 0.5) / fw;
                return 1 - saturate(min(g.x, g.y) - w * 0.5 + 0.5);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                float dist = length(i.world - _WorldSpaceCameraPos);
                float fog = smoothstep(_Fog.x, _Fog.y, dist);
                // the floor: a little lighter toward the middle, darker far off before the haze takes it
                float r = length(p - _Center.xz);
                float pool = exp(-(r * r) / (_Center.w * _Center.w));
                float3 c = _Base.rgb * (0.85 + 0.35 * pool) + _Accent.rgb * pool * (0.05 + 0.10 * _Flare);
                // the lines: minor every cell, major every four, fading out with distance (no moire)
                float minor = grid(p, _Cell, 1.2), major = grid(p, _Cell * 4, 2.0);
                float lineFade = 1 - smoothstep(_Fog.x * 0.5, _Fog.y * 0.8, dist);
                float ln = max(minor * 0.55, major) * lineFade;
                float3 lc = lerp(_Line.rgb, lerp(_Line.rgb, _Accent.rgb, 0.35), pool);
                c = lerp(c, lc, ln * 0.85);
                c += lc * ln * pool * 0.25;                       // (a glow where the light pools)
                // the shadows under the winners
                for (int k = 0; k < 4; k++)
                {
                    float4 s = _Shadows[k];
                    if (s.w <= 0) continue;
                    float2 d = (p - s.xz) / s.w;
                    float sh = exp(-dot(d, d) * 2.2) * saturate(1 - abs(i.world.y - s.y) / (s.w * 4)) ;
                    c *= 1 - 0.55 * sh;
                }
                // far off, into the sky's haze
                c = lerp(c, _Haze.rgb, fog);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
