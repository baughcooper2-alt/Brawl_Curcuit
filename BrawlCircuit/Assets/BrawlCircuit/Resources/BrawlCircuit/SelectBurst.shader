// The fighter select's moving background (GameUI.SelectLook.cs draws it over the whole screen with Graphics.DrawTexture):
// an ink-and-light burst in the select's blues, like a versus screen. A dark, saturated navy with smoky ink swirls (flat
// toon tones with bright rims, not real smoke), broad paint strokes, a light burst behind the player panels with a
// colour bloom behind each fighter (flaring as a chip lands), bright diagonal streaks racing up and right, electric
// crackle, black speed lines and drifting sparks, all falling away into a dark vignette. Worked out per pixel from a
// few numbers: no textures.
Shader "BrawlCircuit/SelectBurst"
{
    Properties
    {
        _MainTex ("(Graphics.DrawTexture's texture, unused)", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Opaque" "IgnoreProjector"="True" }
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Aspect;         // the screen's width / height
            float _T;              // seconds
            float4 _Focus;         // the burst: centre (x, y down, in screen heights), radius
            float4 _Blooms[4];     // behind each player's fighter: centre, radius, strength (0: none)
            float4 _BloomCols[4];

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float2 hash22(float2 p)
            {
                float3 p3 = frac(float3(p.x, p.y, p.x) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash12(i);
                float b = hash12(i + float2(1.0, 0.0));
                float c = hash12(i + float2(0.0, 1.0));
                float d = hash12(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // noise with straight runs and sharp kinks (the bolts' zigzag)
            float plnoise(float x)
            {
                float i = floor(x);
                return lerp(hash11(i), hash11(i + 1.0), frac(x));
            }

            float fbm3(float2 p)
            {
                float s = 0.0;
                float a = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    s += a * vnoise(p);
                    p = float2(p.x * 1.6 + p.y * 1.2, p.y * 1.6 - p.x * 1.2);
                    a *= 0.5;
                }
                return s / 0.875;
            }

            float3 Burst(float2 uv)
            {
                float t = _T;
                float2 p = float2(uv.x * _Aspect, 1.0 - uv.y);          // screen heights, y down
                float px = fwidth(p.x);                                // one pixel, in screen heights
                float2 d = p - _Focus.xy;
                float r = length(d * float2(0.72, 1.0)) / _Focus.z;    // 0 at the burst's heart, 1 at its rim (a wide oval)
                float ang = atan2(d.y, d.x);
                float heat = 1.0 - smoothstep(0.1, 1.35, r);            // near the heart: brighter and busier

                // a dark, saturated navy, a stronger blue toward the burst
                float3 col = lerp(float3(0.006, 0.014, 0.06), float3(0.02, 0.06, 0.24), heat);

                // smoky ink swirls: domain-warped noise cut into flat tones (vapour, a violet core, black ink pools)
                // with thin cyan rims, drifting (6 noise lookups a pixel in all: this runs over the whole screen)
                float2 q = p * 2.1 + float2(t * 0.03, -t * 0.018);
                float2 warp = float2(vnoise(q * 0.9 + float2(0.0, t * 0.06)), vnoise(q * 0.9 + float2(5.2, 1.3) - t * 0.05));
                float n = fbm3(q * 1.2 + warp * 1.8 + float2(-t * 0.04, t * 0.025));
                float aa = fwidth(n) * 0.75 + 0.0004;
                float vapour = smoothstep(0.53 - aa, 0.53 + aa, n);
                float core = smoothstep(0.64 - aa, 0.64 + aa, n);
                float pool = smoothstep(0.42 + aa, 0.42 - aa, n);
                float rimLine = 1.0 - smoothstep(aa * 0.5, aa * 1.5, abs(n - 0.53));
                col = lerp(col, float3(0.06, 0.15, 0.52), vapour * 0.65);
                col = lerp(col, float3(0.20, 0.10, 0.55), core * 0.55);
                col = lerp(col, float3(0.0, 0.003, 0.02), pool * 0.85);
                col += float3(0.2, 0.6, 1.0) * rimLine * (0.08 + 0.3 * heat);

                // the light burst: a glow and soft rays turning slowly
                float rays = pow(abs(sin(ang * 6.0 + t * 0.12 + 1.7 * sin(ang * 2.0 - t * 0.17))), 8.0);
                col += float3(0.05, 0.24, 0.85) * heat * heat * heat * 0.6;
                col += float3(0.25, 0.60, 1.0) * rays * heat * heat * 0.2;

                // broad paint strokes slanting across, dry-brushed (blue, now and then magenta)
                float2 sd = float2(0.92, -0.39);                       // the streaks' way: up and to the right
                float along = dot(p, sd);
                float across = dot(p, float2(0.39, 0.92));
                float sb = across * 2.4 + 0.12 * sin(along * 2.3 + t * 0.4);
                float sbh = hash11(floor(sb) + 17.0);
                float sbf = abs(frac(sb) - 0.5) * 2.0;
                float bristle = vnoise(float2(along * 2.5 - t * 0.05, across * 70.0));
                float stroke = step(0.6, sbh) * (1.0 - smoothstep(0.3, 0.5, sbf + bristle * 0.35));
                float3 strokeCol = lerp(float3(0.05, 0.26, 0.85), float3(0.55, 0.10, 0.42), step(0.9, sbh));
                col = lerp(col, strokeCol, stroke * (0.25 + 0.35 * heat));

                // a colour bloom behind each player's fighter: paint-edged (by the swirls), a hot core
                float paintEdge = n - 0.5;
                for (int k = 0; k < 4; k++)
                {
                    float4 b = _Blooms[k];
                    float bd = length((p - b.xy) * float2(0.8, 1.0)) / max(b.z, 0.001) + paintEdge * 0.55;
                    float g = saturate(1.0 - bd);
                    g *= g;
                    col += _BloomCols[k].rgb * g * b.w;
                    col += float3(0.55, 0.75, 1.0) * g * g * g * b.w * 0.35;
                }

                // bright diagonal streaks racing up and right in lanes, brightest at their heads
                float la = across * 30.0;
                float li = floor(la);
                float h1 = hash11(li * 1.37 + 3.1);
                float h2 = hash11(li * 2.11 + 7.7);
                float h3 = hash11(li * 0.71 + 1.9);
                float seg = frac(along * (0.3 + 0.5 * h2) - t * (0.35 + 1.1 * h3) + h1 * 7.0);
                float len = 0.12 + 0.3 * h2;
                float laneF = abs(frac(la) - 0.5) * 2.0;
                float laneAA = px * 30.0 * 2.0;
                float wid = 0.05 + 0.15 * h3;
                float head = step(0.5, h1) * step(seg, len) * pow(seg / len, 2.0);
                float thin = 1.0 - smoothstep(wid, wid + laneAA, laneF);
                float soft = 1.0 - smoothstep(0.0, 1.0, laneF);
                col += float3(0.50, 0.85, 1.0) * head * (thin + soft * 0.2) * (0.2 + 0.9 * heat);

                // electric crackle: a few short jagged bolts flicking out from the burst's rim, redrawn 12 times a second
                // like hand-drawn effects
                float tf = floor(t * 12.0);
                for (int j = 0; j < 3; j++)
                {
                    float hb = hash11(tf * 1.7 + float(j) * 13.1);
                    float on = step(0.5, hash11(tf * 0.9 + float(j) * 5.3));
                    float ba = hb * 6.2831853;
                    float2 dir = float2(cos(ba), sin(ba));
                    float bu = dot(d, dir) / _Focus.z;                  // along the bolt (burst radii)
                    float bv = dot(d, float2(-dir.y, dir.x));           // across it (screen heights)
                    float s0 = 0.4 + 0.3 * hash11(hb * 91.0);
                    float s1 = s0 + 0.25 + 0.35 * hash11(hb * 37.0);
                    float jag = (plnoise(bu * 9.0 + hb * 50.0) - 0.5) * 0.07 + (plnoise(bu * 33.0 + hb * 20.0) - 0.5) * 0.02;
                    float k = saturate((bu - s0) / (s1 - s0));
                    float off = abs(bv - jag * (0.3 + k));
                    float wdt = 0.003 * (1.0 - k) + px * 0.6;
                    float span = on * step(s0, bu) * step(bu, s1);
                    col += float3(0.55, 0.9, 1.0) * span * (1.0 - smoothstep(wdt, wdt + px * 1.5, off));
                    col += float3(0.15, 0.5, 1.0) * span * (1.0 - smoothstep(0.0, 0.025, off)) * 0.35 * (1.0 - k);
                }

                // black speed lines radiating from the burst, longer and darker toward the edges (the heart stays clear)
                float sa = ang / 6.2831853 * 96.0;
                float si = floor(sa);
                float tick = floor(t * 9.0);
                float sh = hash11(si * 3.3 + tick * 0.618);
                float r0 = 0.4 + 0.45 * hash11(si * 1.9 + tick * 1.13);
                float swAA = 2.0 * px / max(0.0001, length(d) * 6.2831853 / 96.0);
                float sw = abs(frac(sa) - 0.5) * 2.0;
                float speedLine = step(0.5, sh) * (1.0 - smoothstep(0.3, 0.3 + swAA, sw)) * smoothstep(r0, r0 + 0.3, r);
                col *= 1.0 - 0.85 * speedLine;

                // drifting sparks, two layers (the near one bigger and quicker)
                for (int L = 0; L < 2; L++)
                {
                    float fl = float(L);
                    float2 g = p * (8.0 + 9.0 * fl) - float2(0.5 + 0.5 * fl, -0.8 - 0.6 * fl) * t;
                    float2 hh = hash22(floor(g) + fl * 31.0);
                    float dd = length(frac(g) - (0.25 + 0.5 * hh));
                    float tw = (0.55 + 0.45 * sin(t * (2.0 + 3.0 * hh.y) + hh.x * 40.0)) * step(0.6, hh.y);
                    float spark = 1.0 - smoothstep(0.0, 0.03 + 0.05 * hh.x, dd);
                    float halo = (1.0 - smoothstep(0.0, 0.22, dd)) * 0.18;
                    float3 sparkCol = lerp(float3(0.45, 0.85, 1.0), float3(1.0, 0.45, 0.75), step(0.88, hh.x));
                    col += sparkCol * (spark + halo) * tw * (0.3 + 0.7 * heat);
                }

                // the vignette: the edges fall away to near black, hardest in the corners
                float2 vq = (uv - float2(0.5, 0.45)) * float2(1.0, 1.15);
                col *= 0.06 + 0.94 * smoothstep(0.8, 0.22, length(vq));
                return col;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return fixed4(Burst(i.uv), 1.0);
            }
            ENDCG
        }
    }
}
