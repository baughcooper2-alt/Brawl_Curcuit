// Swing trails (a blade's arc): vertex colour x _Color, additive or alpha blended, both faces, no depth writes.
// _Style picks a Smash-style look for a swing trail (SwingTrail.Styles; 0: the plain vertex-coloured ribbon, as every
// other user of this shader draws). The trail's mesh gives each vertex uv = (age 0 newest..1 oldest, across 0 grip..1 edge,
// s: how far along the swing's path, seed: the swing's own random number), so the patterns stay put on the swing.
Shader "BrawlCircuit/Trail"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        // An effect preset's dressing (as in Unlit.shader): _Tint multiplies, _Whiten mixes toward white.
        _Tint ("Tint", Color) = (1,1,1,1)
        _Whiten ("Whiten", Float) = 0
        _Style ("Style", Float) = 0
        _Rim ("Second colour", Color) = (1,1,1,1)
        _Symmetric ("Centred streak", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float4 _Tint;
            float _Whiten, _Style, _Symmetric;
            float4 _Rim;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color * _Color; o.uv = v.uv; return o; }

            float hash1(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float noise1(float x) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(hash1(i), hash1(i + 1), f); }
            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash2(i), hash2(i + float2(1, 0)), f.x), lerp(hash2(i + float2(0, 1)), hash2(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p) { return noise2(p) * 0.6 + noise2(p * 2.1 + 3.7) * 0.3 + noise2(p * 4.3 + 9.1) * 0.1; }

            // The styled ribbon. base: the trail's colour (alpha already fading with age); a: age; e: toward the leading edge (a
            // sweep's tip side, a streak's middle); s: along the path; seed: the swing's.
            float4 Styled(float4 base, float a, float e, float s, float seed)
            {
                int style = (int)round(_Style);
                float3 white = float3(1, 1, 1);
                float3 rim = _Rim.rgb;
                // 1 standard (Lucina): clear at the grip, solid colour, a white band along the edge
                if (style == 1)
                {
                    float3 c = lerp(base.rgb, white, smoothstep(0.78, 0.97, e) * 0.85);
                    c = lerp(c * 0.82, c, smoothstep(0.1, 0.6, e)); // a little deeper toward the grip
                    return float4(c, base.a * smoothstep(0.0, 0.35, e));
                }
                // 2 edge (Marth's strong tip): the standard, with a darker band inside a hard bright rim that outlasts the rest
                if (style == 2)
                {
                    float3 c = lerp(base.rgb * 0.62, base.rgb, smoothstep(0.15, 0.7, e));
                    float band = smoothstep(0.72, 0.84, e) * (1 - smoothstep(0.86, 0.9, e));
                    c = lerp(c, base.rgb * 0.45, band * 0.7);
                    float edge = smoothstep(0.9, 0.95, e);
                    c = lerp(c, white, edge);
                    float alpha = max(base.a * smoothstep(0.0, 0.3, e), edge * saturate(1.25 - a) * _Color.a);
                    return float4(c, alpha);
                }
                // 3 heavy (Ike: a heavy blade, frenzied) and 4 blunt (Young Link: a strike more than a cut): streaks along the
                // swing that end raggedly at different ages; heavy ones finer and hotter, with white flecks
                if (style == 3 || style == 4)
                {
                    float freq = style == 3 ? 16 : 8;
                    float n = noise1(e * freq + seed * 37);
                    float ends = (style == 3 ? 0.25 : 0.4) + 0.75 * n;     // each streak runs out at its own age
                    float keep = 1 - smoothstep(ends - 0.08, ends, a);
                    float3 c = lerp(rim, base.rgb, smoothstep(0.1, 0.75, e));
                    float fleck = smoothstep(0.72, 0.9, noise1(e * freq * 1.7 + seed * 11 + s * 0.15));
                    c = lerp(c, white, max(fleck * 0.85, smoothstep(0.86, 0.98, e) * 0.9));
                    float alpha = base.a * smoothstep(0.0, 0.25, e) * lerp(1, keep, smoothstep(0.08, 0.3, a));
                    return float4(c, alpha * (0.75 + 0.25 * n));
                }
                // 5 two-tone (Pit's two-coloured weapon): the body in its colour, the second colour along the edge and the grip
                if (style == 5)
                {
                    float3 c = base.rgb;
                    float streaks = smoothstep(0.65, 0.9, noise1(e * 11 + seed * 5));
                    c = lerp(c, white, streaks * 0.55);
                    float edge = smoothstep(0.86, 0.92, e), grip = 1 - smoothstep(0.1, 0.16, e);
                    c = lerp(c, rim, max(edge, grip * 0.8));
                    return float4(c, base.a * smoothstep(0.0, 0.12, e));
                }
                // 6 electric (Shulk's: an electronic blade): a faint glow, two jagged bright lines crackling along it
                if (style == 6)
                {
                    float t = floor(_Time.y * 30);
                    float lineA = 0.68 + 0.18 * (noise1(s * 1.3 + seed * 9 + t * 0.7) - 0.5) * 2;
                    float lineB = 0.88 + 0.08 * (noise1(s * 2.1 + seed * 3 + t * 1.1) - 0.5) * 2;
                    float wA = 1 - smoothstep(0.015, 0.05, abs(e - lineA));
                    float wB = 1 - smoothstep(0.01, 0.035, abs(e - lineB));
                    float glow = (1 - smoothstep(0.0, 0.2, abs(e - lineA))) * 0.45 + smoothstep(0.55, 1, e) * 0.25;
                    float core = max(wA, wB);
                    float3 c = lerp(base.rgb, white, core);
                    return float4(c, base.a * saturate(glow + core));
                }
                // 7 wind (Bayonetta's: wispy): broken streaks in two colours, gaps between them
                if (style == 7)
                {
                    float lane = floor(e * 9);
                    float on = step(0.38, noise1(s * 0.35 + lane * 7.3 + seed * 13));
                    float inLane = smoothstep(0.0, 0.2, frac(e * 9)) * (1 - smoothstep(0.65, 1, frac(e * 9)));
                    float3 c = lerp(base.rgb, rim, step(0.5, hash1(lane + seed * 3)));
                    c = lerp(c, white, smoothstep(0.85, 1, e) * 0.7);
                    float alpha = base.a * lerp(on * inLane, 1, smoothstep(0.9, 0.97, e)) * smoothstep(0.0, 0.25, e);
                    return float4(c, alpha);
                }
                // 8 flame (Pyra's burning sword): hot yellow at the edge to orange inside, the tail eaten away into tongues of
                // flame with dark red at their edges
                if (style == 8)
                {
                    float n = fbm(float2(s * 0.45 + seed * 17, e * 3.2 - _Time.y * 2.5));
                    float burn = a * 1.15 + (1 - e) * 0.35;              // older and further from the edge burns away first
                    float cut = n - burn;
                    float keep = smoothstep(-0.02, 0.05, cut);
                    float3 hot = lerp(rim, white, 0.35);
                    float3 c = lerp(base.rgb, hot, smoothstep(0.55, 0.95, e) * 0.8 + smoothstep(0.25, 0.5, cut) * 0.4);
                    float scorch = 1 - smoothstep(0.0, 0.1, cut);         // a dark rim where the flame is being eaten
                    c = lerp(c, float3(0.45, 0.06, 0.02), scorch * 0.75);
                    return float4(c, base.a * keep * smoothstep(0.0, 0.18, e));
                }
                // 9 beam (Travis's beam katana: a thing of light, not fading): a white core band in a coloured glow, solid to
                // the end of its life
                if (style == 9)
                {
                    float core = smoothstep(0.35, 0.55, e) * (1 - smoothstep(0.93, 0.99, e));
                    float3 c = lerp(base.rgb, white, core);
                    float alpha = base.a * (0.55 + 0.45 * core) * smoothstep(0.0, 0.2, e);
                    return float4(c, alpha);
                }
                // 10 clean (every swing now): flat white, hard-edged: a solid band at the front of the swing, a see-through one
                // outside it, the tail cut into speed lines that each end at their own age; the second colour edges it
                if (style == 10)
                {
                    float w = max(fwidth(e), 1e-4), wa = max(fwidth(a), 1e-4);
                    float lane = noise1(e * 7 + seed * 41) * 0.75 + noise1(e * 17 + seed * 13) * 0.25;
                    float ends = 0.3 + 0.75 * lane;                              // (each lane's own age to stop at)
                    float on = saturate((ends - a) / wa + 0.5);
                    float inner = saturate((e - (0.42 + 0.4 * a)) / w + 0.5);     // the solid white, narrowing with age
                    float rimK = 1 - saturate((e - 0.13) / w + 0.5);
                    float3 c = lerp(lerp(float3(0.8, 0.87, 0.97), white, inner) * base.rgb, rim, rimK); // (base: white, or the swing's own colour)
                    float alpha = lerp(0.5, 0.94, inner);
                    alpha = lerp(alpha, 0.6, rimK) * saturate(e / w);
                    return float4(c, alpha * on * base.a);
                }
                return base;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float4 c = i.color;
                if (_Style > 0.5)
                {
                    float e = _Symmetric > 0.5 ? 1 - abs(i.uv.y * 2 - 1) : i.uv.y;
                    c = Styled(c, saturate(i.uv.x), saturate(e), i.uv.z, i.uv.w);
                }
                c *= _Tint;
                c.rgb = lerp(c.rgb, 1, _Whiten);
                return fixed4(c.rgb, saturate(c.a));
            }
            ENDCG
        }
    }
}
