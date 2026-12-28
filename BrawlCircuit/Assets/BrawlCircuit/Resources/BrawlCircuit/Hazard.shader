// The stages' hazards (EffectsView.Hazards.cs), each drawn on a quad, uv 0..1 across and up.
//   _Kind 0  a test laser: a white core in its colour, fine lines running down it
//         1  a geyser: painted water shooting up, its edges and top torn by noise
//         2  a firework's trail: a tapering streak of sparks
//         3  the mark on the deck where one will strike: a dashed ring turning, filling as it comes
//         4  a warning sign: a rounded triangle with an exclamation mark
//         5  chevrons running along the deck, the way something is about to come through
//         6  a flyer's lights: a soft halo round it and a headlight beam ahead (uv x: the way it flies)
// _T: time in frames, _Grow: how far along it is (0..1), _Alpha: fading, _Size: its width and height in world units.
Shader "BrawlCircuit/Hazard"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        _Color ("Colour", Color) = (1,0.3,0.2,1)
        _Hot ("Bright colour", Color) = (1,1,1,1)
        _T ("Time", Float) = 0
        _Grow ("Grow", Float) = 1
        _Alpha ("Alpha", Float) = 1
        _Size ("Size", Vector) = (10,10,0,0)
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
            float _Kind, _T, _Grow, _Alpha;
            float4 _Color, _Hot, _Size;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }

            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash2(i), hash2(i + float2(1, 0)), f.x), lerp(hash2(i + float2(0, 1)), hash2(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p) { return noise2(p) * 0.55 + noise2(p * 2.1 + 3.7) * 0.3 + noise2(p * 4.3 + 9.1) * 0.15; }
            float4 pre(float3 c, float a, float add) { return float4(c * a, a * (1 - add)); } // (add 1: light, 0: paint)
            float tri(float2 p, float r) // distance to a triangle standing on its base, corners at r
            {
                const float k = 1.7320508;
                p.x = abs(p.x) - r; p.y = p.y + r / k;
                if (p.x + k * p.y > 0) p = float2(p.x - k * p.y, -k * p.x - p.y) / 2;
                p.x -= clamp(p.x, -2 * r, 0);
                return -length(p) * sign(p.y);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float2 w = i.uv * _Size.xy; // world units
                int kind = (int)round(_Kind);
                float4 c = 0;
                if (kind == 0)
                {
                    float wob = 1 + 0.07 * sin(_T * 0.9 + w.y * 0.09);
                    float x = abs(p.x) * wob / max(0.02, _Grow);
                    float core = smoothstep(0.42, 0.30, x), body = smoothstep(0.66, 0.50, x), halo = pow(saturate(1 - abs(p.x)), 2.4) * _Grow;
                    float rings = smoothstep(0.55, 0.95, sin(w.y * 0.55 + _T * 1.1)) * body;
                    float3 col = lerp(_Color.rgb, _Hot.rgb, saturate(core + rings * 0.35));
                    c = pre(col, body * 0.94, 0.25) + pre(_Color.rgb, halo * 0.55, 1);
                }
                else if (kind == 1)
                {
                    float up = _T * 1.9;
                    float n = fbm(float2(w.x * 0.24, (w.y - up) * 0.055)), n2 = fbm(float2(w.x * 0.55 + 7, (w.y - up * 1.25) * 0.12));
                    float width = lerp(0.62, 0.95, smoothstep(0.55, 1.0, i.uv.y / max(0.05, _Grow))) * lerp(1.12, 1, smoothstep(0, 0.12, i.uv.y));
                    float top = _Grow - (n2 - 0.4) * 0.22 - p.x * p.x * 0.10;
                    float edge = width - abs(p.x) - (n - 0.45) * 0.55;
                    float a = smoothstep(0, 0.10, edge) * smoothstep(0, 0.05, top - i.uv.y);
                    float streak = smoothstep(0.42, 0.62, n2);
                    float3 col = lerp(_Color.rgb * 0.62, _Color.rgb, smoothstep(0.30, 0.52, n));
                    col = lerp(col, _Hot.rgb, max(streak * 0.75, smoothstep(0.28, 0.06, edge)));
                    c = pre(col, a * 0.93, 0);
                }
                else if (kind == 2)
                {
                    float x = abs(p.x), head = _Grow;
                    float2 g = float2(w.x * 0.55, (w.y + _T * 0.45) * 0.34), cell = floor(g); // (round sparks, one to a cell, falling back)
                    float along = i.uv.y / max(0.02, head);
                    float taper = lerp(0.35, 0.62, along);
                    float n = fbm(float2(w.x * 0.8, (w.y - _T * 0.6) * 0.16));
                    float a = smoothstep(taper, taper * 0.2, x) * step(i.uv.y, head) * lerp(0.35, 1, along * along);
                    float2 q = frac(g) - 0.25 - 0.5 * float2(hash2(cell + 5), hash2(cell + 9));
                    float sparks = step(0.45, hash2(cell)) * smoothstep(0.26, 0.10, length(q * float2(1, 1.1))) * step(i.uv.y, head) * smoothstep(1, 0.55, x) * lerp(0.4, 1, along);
                    c = pre(lerp(_Color.rgb, _Hot.rgb, smoothstep(0.35, 0.0, x) * along), a * (0.55 + 0.45 * n), 0.8) + pre(_Hot.rgb, sparks * 0.9, 1);
                }
                else if (kind == 3)
                {
                    float r = length(p), an = atan2(p.y, p.x);
                    float px = fwidth(r) * 1.2;
                    float dash = smoothstep(-0.35, -0.05, sin(an * 8 + _T * 0.06));
                    float ring = smoothstep(0.76 - px, 0.76, r) * smoothstep(0.97, 0.97 - px, r) * dash;
                    float inner = smoothstep(_Grow * 0.74 + px, _Grow * 0.74 - px, r);
                    float rim = inner * smoothstep(_Grow * 0.74 - 0.10, _Grow * 0.74, r);
                    float pulse = 0.75 + 0.25 * sin(_T * lerp(0.25, 0.7, _Grow));
                    c = pre(_Color.rgb, inner * 0.5, 0.15) + pre(_Hot.rgb, rim * 0.8, 0.3) + pre(_Color.rgb, ring * pulse, 0.15);
                }
                else if (kind == 4)
                {
                    float2 q = p * 1.18 + float2(0, 0.16);
                    float d = tri(q, 0.72) - 0.16;
                    float px = fwidth(d) * 1.2;
                    float outer = smoothstep(px, -px, d), fill = smoothstep(px, -px, d + 0.11);
                    float bar = smoothstep(px, -px, max(abs(q.x) - lerp(0.085, 0.13, saturate(q.y + 0.3)), abs(q.y - 0.12) - 0.30));
                    float dotd = smoothstep(px, -px, length(q - float2(0, -0.37)) - 0.115);
                    float3 ink = float3(0.03, 0.05, 0.12);
                    float3 col = lerp(ink, _Color.rgb, fill);
                    col = lerp(col, ink, max(bar, dotd));
                    c = pre(col, outer, 0);
                }
                else if (kind == 6)
                {
                    float halo = saturate(1 - length(p * float2(1.9, 1.25)));
                    float ahead = saturate(p.x), beam = smoothstep(0.10 + ahead * 0.55, 0.0, abs(p.y + 0.10 * ahead)) * smoothstep(0.12, 0.30, p.x) * pow(saturate(1 - p.x), 1.4);
                    c = pre(_Color.rgb, halo * halo * 0.85, 0.85) + pre(_Hot.rgb, beam * 0.55, 0.9);
                }
                else
                {
                    float2 q = float2(w.x, (i.uv.y - 0.5) * _Size.y);
                    float s = frac((q.x + abs(q.y) * 0.9) / 22 - _T * 0.045);
                    float ends = smoothstep(1, 0.9, abs(p.y)) * smoothstep(0, 0.1, i.uv.x) * smoothstep(1, 0.9, i.uv.x);
                    float a = smoothstep(0.0, 0.03, s) * smoothstep(0.44, 0.41, s) * ends, edge = 1 - smoothstep(0.05, 0.08, s) * smoothstep(0.39, 0.36, s);
                    c = pre(lerp(_Color.rgb, _Hot.rgb, edge), a * 0.92, 0.1) + pre(_Hot.rgb, ends * 0.16, 0.3);
                }
                return c * _Alpha;
            }
            ENDCG
        }
    }
}
