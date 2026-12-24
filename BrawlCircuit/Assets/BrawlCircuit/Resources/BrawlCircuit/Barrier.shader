// The arena's edge (EffectsView.Barrier.cs): a wall of hexagon light standing on the line a fighter is knocked out past.
// It lights up round someone flying at it (_Show), and when they go through (_Break: frames since, below 0 not yet) a ring
// runs out from the point and the cells it passes blow out. uv: the place on the wall, in halves of the screen's height,
// 0,0 where they cross.
Shader "BrawlCircuit/Barrier"
{
    Properties { _Color ("Color", Color) = (0.3,0.9,1,1) _Show ("Show", Float) = 0 _Break ("Break", Float) = -1 _Age ("Age", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "KoDepth.cginc"
            float4 _Color;
            float _Show, _Break, _Age;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata i) { v2f o; o.pos = KoPos(i.vertex.xyz); o.uv = i.uv; return o; }
            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            fixed4 frag (v2f i) : SV_Target
            {
                // the hexagon this point is in: its middle, and how near its edge (0 middle, 1 edge)
                const float2 s = float2(1, 1.7320508);
                float2 p = i.uv * 7.5;
                float2 a = p - s * floor(p / s) - s * 0.5, q = p - s * 0.5, b = q - s * floor(q / s) - s * 0.5;
                float2 g = dot(a, a) < dot(b, b) ? a : b, mid = (p - g) / 7.5;
                float2 h = abs(g);
                float edge = max(dot(h, s * 0.5), h.x) * 2;
                float w = fwidth(edge) + 0.02;
                float rim = smoothstep(0.86 - w, 0.92, edge), inner = smoothstep(0.35, 0.95, edge);
                float r = length(i.uv), rc = length(mid), n = hash(floor(mid * 40 + 0.5));
                float glint = 0.5 + 0.5 * sin(_Age * 0.22 + n * 6.28 - rc * 5);
                float lit = (rim * 0.95 + inner * 0.22 + 0.05 + 0.16 * glint * glint);
                float3 col = _Color.rgb;
                float alpha;
                if (_Break < 0) alpha = _Show * exp(-r * r * 3.2) * lit;
                else
                {
                    float wave = 1.5 * (1 - exp(-_Break * 0.075)), fade = saturate(1 - _Break / 40);
                    float left = smoothstep(wave - 0.16, wave - 0.04, rc - n * 0.1);       // the cells it hasn't reached
                    float ring = exp(-pow((rc - wave) / 0.11, 2));
                    alpha = (exp(-r * r * 0.9) * lit * left + ring * (0.35 + rim)) * fade;
                    col = lerp(col, float3(1, 1, 1), saturate(ring * 0.75));
                }
                return fixed4(col, saturate(alpha));
            }
            ENDCG
        }
    }
    FallBack Off
}
