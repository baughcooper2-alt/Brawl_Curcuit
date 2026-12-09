// The finishing blow's burst (EffectsView.FinishBlast; Smash Ultimate's KO zoom): the whole screen behind the fighters,
// worked out per pixel round the point of impact (_Center). Back to front:
//   * long red rays and cream-yellow flame tongues (orange at their sides, red at their roots) flaring out of the impact,
//     their jagged sides running outward, black between them and in the far corners; every 0.2 s a wave of heat rushes out
//     along them;
//   * bright yellow streaks shooting outward in bursts;
//   * a dark red, almost black heart with sharp spikes of every length, in a red glow (_Core: its size, in screen heights);
//   * lightning cracking outward (_BoltA / _BoltB, worked out each frame by EffectsView.FinishBolts): cream-yellow bolts in
//     an orange glow, red bolts with white cores, black cracks in a red aura;
//   * thin white lines round the screen's edges pointing in at the impact, each growing and shrinking a little.
// _Fade 0..1 is the end: the heart swells over the screen as the flames die; _Alpha fades the lot out.
// FINISH_LITE (Medium and Low performance): the lower fidelity burst: one ring of flames, plain red stripes for the rays,
// the heart, four bolts at most; no yellow streaks, heat waves, fine streaks or edge lines.
// Every pixel works it all out, so it's drawn small (EffectsView.FinishTex: ~760 rows, the lite one 540) with Graphics.Blit
// (p from the texture's uv), and FINISH_SHOW, on a quad over the whole view behind the fighters, shows it stretched over the
// screen (_MainTex, faded by _Alpha). It's kept cheap too: arithmetic hashes (no sin), every random a tongue or lane needs
// from one hash, and the bolts' randoms rolled on the CPU, a pixel only working one out when it's near it.
// p: in screen heights from the bottom left (y up), _Aspect wide.
Shader "BrawlCircuit/FinishBurst"
{
    Properties
    {
        _Center ("Impact (screen heights)", Vector) = (0.9, 0.5, 0, 0)
        _Aspect ("Aspect", Float) = 1.78
        _Age ("Age (seconds)", Float) = 0
        _Core ("Heart size", Float) = 0.16
        _Fade ("End", Range(0,1)) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        _Seed ("Seed", Float) = 0
        _MainTex ("The drawn burst (FINISH_SHOW)", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local __ FINISH_LITE
            #pragma multi_compile_local __ FINISH_SHOW
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Center;
            float _Aspect, _Age, _Core, _Fade, _Alpha, _Seed;
            float4 _BoltA[10]; // each bolt: its way (x, y), from r0 to r1 (screen heights out from the impact)
            float4 _BoltB[10]; // its zigzag's size, kind (0 yellow, 1 red, 2 black), strength now (0: none), zigzag seed

            struct v2f { float4 pos : SV_POSITION; float4 scr : TEXCOORD0; float2 uv : TEXCOORD1; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.scr = ComputeScreenPos(o.pos);
                o.uv = v.texcoord.xy;
                return o;
            }

            // CORE BEGIN
            #ifdef FINISH_LITE
            #define BOLTS 4
            #else
            #define BOLTS 10
            #endif

            // randoms 0..1 from two numbers, arithmetic only (Dave Hoskins' hashes): one, and four at once
            float H2(float a, float b)
            {
                float3 p3 = frac(float3(a, b, a + _Seed) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float4 H4(float a, float b)
            {
                float4 p4 = frac(float4(a, b, a + _Seed, b - _Seed) * float4(0.1031, 0.1030, 0.0973, 0.1099));
                p4 += dot(p4, p4.wzxy + 33.33);
                return frac((p4.xxyz + p4.yzzw) * p4.zywx);
            }

            // piecewise-linear noise in -1..1: straight runs and sharp kinks (a bolt's zigzag)
            float Zig(float x, float salt)
            {
                float i = floor(x);
                return lerp(H2(i, salt), H2(i + 1.0, salt), frac(x)) * 2.0 - 1.0;
            }

            // How far the screen's edge is from c the way d (unit) points.
            float EdgeDist(float2 c, float2 d)
            {
                float ex = d.x > 0.0 ? _Aspect - c.x : c.x;
                float ey = d.y > 0.0 ? 1.0 - c.y : c.y;
                return min(ex / max(abs(d.x), 0.001), ey / max(abs(d.y), 0.001));
            }

            // One ring of n tongues round the impact (a01: the pixel's angle, 0..1 round; r: its distance; px: one pixel), each
            // its own length (lenLo..lenHi) and width (up to wMax of its slot), starting thin at root (a share of its length),
            // widest a little past half way, sharp at its tip; its sides zigzag, the zigzags running outward.
            // x: inside it (0..1), y: how far along it (0 root, 1 tip), z: which tongue (0..1 random), w: inside its core (the
            // middle `inner` of its width).
            float4 Tongues(float a01, float r, float px, float n, float lenLo, float lenHi, float wMax, float root, float jag, float inner, float salt)
            {
                float s = a01 * n + H2(salt, 9.0) * n;
                float i = floor(s);
                i = i - n * floor(i / n);
                float f = frac(s);
                float4 hv = H4(i, salt);
                float len = lerp(lenLo, lenHi, hv.x);
                float wid = wMax * lerp(0.55, 1.0, hv.y);
                float off = (hv.z - 0.5) * (1.0 - wid);
                float x = abs(f - 0.5 - off) * 2.0;                     // 0 on its middle line, 1 at the slot's edge
                float u = (r / len - root) / (1.0 - root);
                float prof = smoothstep(0.0, 0.5, u) * (1.0 - pow(saturate(u), 2.5)); // its outline: thin, widest past half way, sharp
                float zr = r * lerp(6.0, 10.0, hv.w) - _Age * 2.4 + hv.x * 5.0;
                float zig = frac(zr) * lerp(0.5, 1.0, H2(floor(zr), salt + 4.0)) * 0.7 + frac(zr * 2.3 + 0.4) * 0.3; // (barbs swept outward, uneven)
                float w = (wid - zig * jag) * prof;
                float aa = px * n / (6.2832 * max(r, 0.001)) * 2.0;    // a pixel, in slot widths
                float span = step(0.0, u) * step(u, 1.0);
                float outer = smoothstep(-aa, aa, w - x) * span;
                float core = smoothstep(-aa, aa, w - wid * (1.0 - inner) * prof - x) * span;
                return float4(outer, saturate(u), hv.x, core);
            }

            float4 Burst(float2 p, float px)
            {
                float t = _Age;
                float2 c = _Center.xy;
                float2 q = p - c;
                float r = length(q);
                float a01 = atan2(q.y, q.x) / 6.2832 + 0.5;
                float live = saturate(1.0 - _Fade * 2.0);                 // (the flames and lightning die in the first half of the end)

                // the red rays, long, reaching the corners (black between them, the far ends darker)
                float3 col = float3(0.0, 0.0, 0.0);
                #ifdef FINISH_LITE
                // (lite: plain stripes the tongues' shape, thin at their roots, widest past half way; each its own shade)
                float sl = a01 * 22.0;
                float hs = H2(floor(sl), 11.0);
                float ru = r / lerp(0.8, 2.4, hs);
                float rw = 0.9 * smoothstep(0.0, 0.5, ru) * (1.0 - ru * ru);
                float raa = px * 22.0 / (6.2832 * max(r, 0.001)) * 2.0;
                float4 ray = float4((1.0 - smoothstep(rw - raa, rw + raa, abs(frac(sl) - 0.5) * 2.0)) * step(ru, 1.0), saturate(ru), hs, 0.0);
                float fine = lerp(0.6, 1.0, frac(hs * 7.0));
                #else
                float4 ray = Tongues(a01, r, px, 22.0, 0.8, 2.4, 1.0, 0.0, 0.2, 1.0, 11.0);
                float fine = 0.65 + 0.35 * H2(floor(a01 * 170.0), 12.0);   // fine dark streaks along them
                #endif
                float3 red = lerp(float3(0.72, 0.02, 0.03), float3(0.92, 0.05, 0.04), smoothstep(0.0, 0.25, ray.y)) * fine;
                red = lerp(red, float3(0.3, 0.0, 0.02), smoothstep(0.65, 1.0, ray.y));
                col = lerp(col, red, ray.x);
                // a red haze round the middle, under the rays
                col = max(col, float3(0.6, 0.02, 0.03) * exp(-r / 0.3) * fine);

                // the flames: cream-yellow tongues, orange round their sides, red at their roots (pulsing as heat rushes out
                // along them every 0.2 s)
                #ifdef FINISH_LITE
                float band = 0.0;
                int layers = 1;
                #else
                float wave = frac(t / 0.2);
                float bx = (r - (0.1 + wave * 1.9)) / 0.22;
                float band = exp(-bx * bx) * (1.0 - wave * 0.6);
                int layers = 2;
                #endif
                for (int k = 0; k < layers; k++)
                {
                    float fk = float(k);
                    float4 tg = Tongues(a01, r, px, 13.0 + fk * 8.0, 0.8 + fk * 0.3, 2.0 + fk * 0.4, 0.9, 0.2 + fk * 0.1, 0.3, 0.69, 21.0 + fk * 10.0);
                    float3 fl = lerp(float3(0.86, 0.06, 0.03), float3(1.0, 0.55, 0.1), smoothstep(0.05, 0.4, tg.y));
                    fl = lerp(fl, float3(1.0, 0.94, 0.66), tg.w * smoothstep(0.22, 0.5, tg.y));
                    fl *= 0.85 + 0.45 * band;
                    col = lerp(col, fl, tg.x * live);
                }

                #ifndef FINISH_LITE
                // yellow streaks shooting out in bursts: each lane one at a time, quick, thin and sharp at both ends
                {
                    float n = 64.0;
                    float s = a01 * n;
                    float i = floor(s);
                    float f = frac(s) - 0.5;
                    float4 lane = H4(i, 31.0);                            // its pace, its start, where in its slot
                    float per = lerp(0.24, 0.4, lane.x);
                    float tt = t + lane.y * per;
                    float cyc = floor(tt / per);
                    float u = frac(tt / per);
                    float4 shot = H4(i + cyc * 1.3, 33.0);                // this time round: there or not, how long
                    float head = 0.15 + u * 1.6;
                    float len = lerp(0.18, 0.45, shot.y);
                    float back = head - r;
                    float along = saturate(back / len);                   // 0 at its head, 1 at its tail
                    float shape = step(0.0, back) * step(back, len);
                    float wdt = 0.0055 * sin(3.1416 * along) / max(r * 6.2832 / n, 0.001);
                    float inLane = 1.0 - smoothstep(wdt, wdt + px * n / (6.2832 * max(r, 0.001)), abs(f + (lane.z - 0.5) * 0.5));
                    float streak = step(0.45, shot.x) * shape * inLane * (1.0 - u * 0.7);
                    col = lerp(col, float3(1.0, 0.95, 0.55), streak * live);
                }
                #endif

                // the heart: dark red, almost black, sharp spikes of every length, a red glow round it
                {
                    float rc = _Core * (1.0 + _Fade * _Fade * 18.0);         // (swelling over the screen at the end)
                    float n1 = 37.0;
                    float s1 = a01 * n1;
                    float i1 = floor(s1);
                    float tri1 = 1.0 - abs(frac(s1) - 0.5) * 2.0;
                    float n2 = 11.0;
                    float s2 = a01 * n2 + 0.37;
                    float i2 = floor(s2);
                    i2 = i2 - n2 * floor(i2 / n2);
                    float tri2 = 1.0 - abs(frac(s2) - 0.5) * 2.0;
                    float spike = max(pow(tri1, 4.0) * lerp(0.3, 1.2, H2(i1, 41.0)), pow(tri2, 6.0) * lerp(0.8, 2.0, H2(i2, 42.0)));
                    float R = rc * (0.55 + 0.8 * spike);
                    float aa = px * 1.5 + r * 0.004;
                    float inside = 1.0 - smoothstep(R - aa, R + aa, r);
                    float glow = exp(-max(r - R, 0.0) / (0.05 + rc * 0.3)) * (1.0 - inside);
                    col = lerp(col, float3(1.0, 0.05, 0.03), glow * 0.6 * live);
                    col *= 1.0 - _Fade * 0.8;                                    // (the rest dims as it goes)
                    float3 heart = lerp(float3(0.0, 0.0, 0.0), float3(0.2, 0.0, 0.01), smoothstep(0.0, R, r) * live);
                    col = lerp(col, heart, inside);
                }

                // lightning cracking outward (each bolt's line, reach and strength from EffectsView.FinishBolts): a pixel only
                // works out a bolt's zigzag when it's near it
                for (int b = 0; b < BOLTS; b++)
                {
                    float4 A = _BoltA[b];
                    float4 B = _BoltB[b];
                    float along = dot(q, A.xy);
                    float across = dot(q, float2(-A.y, A.x));
                    if (B.z <= 0.0 || along < A.z || along > A.w || abs(across) > B.x + 0.09) continue;
                    float k = along * 9.0;
                    float o = (Zig(k, B.w) * 0.75 + Zig(k * 3.1, B.w + 4.0) * 0.25) * B.x * saturate((along - A.z) * 6.0);
                    float dd = abs(across - o) + max(0.0, A.z + 0.05 - along) * 0.3 + max(0.0, along - A.w + 0.05) * 0.3; // (both ends sharp)
                    float life = B.z * live;
                    float thin = 0.6 + 0.4 * saturate(B.z);
                    float core = 1.0 - smoothstep(0.006 * thin, 0.006 * thin + px, dd);
                    float glow = exp(-dd / (0.016 * thin));
                    if (B.y < 0.5)
                    {
                        col = lerp(col, float3(1.0, 0.55, 0.08), glow * 0.8 * life);
                        col = lerp(col, float3(1.0, 0.97, 0.8), core * life);
                    }
                    else if (B.y < 1.5)
                    {
                        col = lerp(col, float3(1.0, 0.08, 0.06), glow * 0.85 * life);
                        col = lerp(col, float3(1.0, 0.85, 0.85), core * life);
                    }
                    else
                    {
                        float aura = exp(-dd / (0.026 * thin));
                        col = lerp(col, float3(1.0, 0.06, 0.04), aura * 0.9 * life);
                        col = lerp(col, float3(0.0, 0.0, 0.0), (1.0 - smoothstep(0.007 * thin, 0.007 * thin + px, dd)) * life);
                    }
                }

                #ifndef FINISH_LITE
                // thin white lines round the edges pointing in at the impact, each growing and shrinking a little
                {
                    float n = 120.0;
                    float s = a01 * n;
                    float i = floor(s);
                    float4 hv = H4(i, 61.0);
                    float f = frac(s) - 0.5 - (hv.y - 0.5) * 0.6;
                    float edge = EdgeDist(c, q / max(r, 0.0001));          // the screen's edge this way
                    float inner = edge * (lerp(0.7, 0.9, hv.z) + 0.04 * sin(t * lerp(6.0, 11.0, hv.w) + hv.x * 40.0));
                    float g = saturate((r - inner) / max(edge - inner, 0.01));   // 0 at its point, 1 at the edge
                    float wdt = lerp(0.0025, 0.006, frac(hv.x * 7.0)) * sqrt(g);
                    float slot = max(r * 6.2832 / n, 0.0001);
                    float edgeLine = step(0.4, hv.x) * step(inner, r) * (1.0 - smoothstep(wdt, wdt + px, abs(f) * slot));
                    col = lerp(col, float3(1.0, 1.0, 1.0), edgeLine * 0.5 * live);
                }
                #endif

                return float4(col, 1.0) * _Alpha;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                #ifdef FINISH_SHOW
                return tex2D(_MainTex, i.scr.xy / i.scr.w) * _Alpha;   // (drawn with _Alpha 1)
                #else
                float2 p = float2(i.uv.x * _Aspect, i.uv.y);
                float px = fwidth(p.y);
                return Burst(p, px);
                #endif
            }
            ENDCG
        }
    }
}
