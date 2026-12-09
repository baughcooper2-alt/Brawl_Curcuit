// A shield breaking (EffectsView.ShieldShatter), as in Smash Ultimate: one sharp burst out of its centre. Its beats are
// counted below in ninths of its life (it lasts 13.5 frames in the game: each "frame" here is 1.5 of them).
//   * frames 0-2: a bright white explosion, a jagged star with cyan-blue edges, and a white flash over it all;
//   * then it swells into a mint-green star with a white heart and a cyan glow round it, its spikes thinning;
//   * purple lightning pulses out round it (twice), white-hot down the middle;
//   * rays of light at half opacity, wide and thin, shoot out every way;
//   * a shockwave ring bursts out of the middle: white, its edges lime green, a faint green glow round it;
// and everything shrinks, thins and fades away by frame 9. Drawn on a quad; p is in units of the ring's full reach,
// _T 0..1 over its life, _Seed the star's spikes and the rays' and bolts' directions.
Shader "BrawlCircuit/ShieldBurst"
{
    Properties
    {
        _T ("Life", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _Quad ("Quad half-size", Float) = 1.5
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
            float _T, _Seed, _Quad;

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

            // distance from p to a jagged line from a to b (kinks set by seed)
            float JagDist(float2 p, float2 a, float2 b, float seed)
            {
                float2 d = b - a;
                float len = max(length(d), 0.001);
                float2 u = d / len;
                float2 q = p - a;
                float s = dot(q, u) / len;
                float h = dot(q, float2(-u.y, u.x));
                float k1 = s * 6.0;
                float j1 = lerp(Hash1(floor(k1) + seed), Hash1(floor(k1) + 1.0 + seed), frac(k1)) - 0.5;
                float k2 = s * 15.0;
                float j2 = lerp(Hash1(floor(k2) + seed * 2.3), Hash1(floor(k2) + 1.0 + seed * 2.3), frac(k2)) - 0.5;
                float off = (j1 * 0.26 + j2 * 0.07) * len;
                float inside = step(0.0, s) * step(s, 1.0);
                return lerp(9.0, abs(h - off), inside) + (1.0 - smoothstep(0.0, 0.08, s)) * 0.02;
            }

            float4 Burst(float2 p)
            {
                float f = _T * 9.0;
                float r = length(p);
                float ang = atan2(p.y, p.x);
                float aa = max(fwidth(r), 0.002);
                float3 white = float3(1.0, 1.0, 1.0);
                float3 cyan = float3(0.32, 0.82, 1.0);
                float3 mint = float3(0.56, 1.0, 0.78);
                float3 lime = float3(0.55, 1.0, 0.28);
                float3 purple = float3(0.66, 0.18, 1.0);

                // rays of light, half opacity
                float rays = 0.0;
                float grow = saturate((f - 0.3) / 2.2);
                float thin = 1.0 - 0.65 * saturate((f - 2.5) / 6.5);
                for (int k = 0; k < 11; k++)
                {
                    float fk = float(k);
                    float ra = (fk + Hash1(fk * 3.1 + _Seed) * 0.8) / 11.0 * 6.2832;
                    float rw = lerp(0.012, 0.085, Hash1(fk * 7.7 + _Seed));
                    float rl = lerp(0.95, 1.65, Hash1(fk * 5.3 + _Seed));
                    float2 dir = float2(cos(ra), sin(ra));
                    float along = dot(p, dir);
                    float perp = abs(dot(p, float2(-dir.y, dir.x)));
                    float wid = rw * (1.0 - 0.55 * saturate(along / rl)) * thin;
                    float reach = rl * grow;
                    float on = step(0.0, along) * (1.0 - smoothstep(reach * 0.8, reach, along));
                    rays = max(rays, exp(-(perp / wid) * (perp / wid)) * on);
                }
                rays *= 0.5 * (1.0 - smoothstep(4.5, 9.0, f));

                // the star: white with cyan-blue edges, then mint green with a white heart, its spikes thinning
                float n = 11.0;
                float sec = (ang / 6.2832 + 0.5) * n;
                float L = 0.4 + 0.6 * Hash1(floor(sec) + _Seed * 1.7);
                float tri = 1.0 - abs(frac(sec) - 0.5) * 2.0;
                float sharp = lerp(1.4, 4.0, saturate(f / 6.5));
                float scale = f < 1.5 ? lerp(0.6, 1.1, f / 1.5) : lerp(1.1, 1.3, saturate((f - 1.5) / 6.0));
                float starR = scale * (0.36 + 0.85 * L * pow(tri, sharp));
                float inStar = 1.0 - smoothstep(starR - aa * 1.5, starR + aa * 1.5, r);
                float edge = smoothstep(starR - 0.2 * scale, starR, r) * inStar;
                float greenK = smoothstep(0.8, 1.8, f);
                float3 starC = lerp(white, mint, greenK * smoothstep(0.06 * scale, 0.3 * scale, r));
                starC = lerp(starC, cyan, edge * (0.75 - 0.2 * greenK));
                float starA = inStar * (1.0 - smoothstep(3.0, 5.6, f));
                float aura = exp(-max(r - starR, 0.0) / 0.13) * (1.0 - inStar) * 0.65 * (1.0 - smoothstep(2.5, 5.5, f));
                float flash = exp(-r * r / 0.55) * (1.0 - smoothstep(0.4, 2.2, f));

                // purple lightning pulsing round it: out from the middle, twice
                float pulse1 = smoothstep(1.2, 1.8, f) * (1.0 - smoothstep(3.6, 4.4, f));
                float pulse2 = smoothstep(4.6, 5.2, f) * (1.0 - smoothstep(7.2, 8.6, f)) * 0.95;
                float boltSeed = _Seed * 5.1 + (f < 4.5 ? 0.0 : 31.0);
                float bp = pulse1 + pulse2;
                float glowP = 0.0;
                float coreP = 0.0;
                for (int b = 0; b < 6; b++)
                {
                    float fb = float(b);
                    float ba = (fb + Hash1(fb * 4.3 + boltSeed) * 0.7) / 6.0 * 6.2832;
                    float bl = lerp(0.7, 1.25, Hash1(fb * 9.1 + boltSeed));
                    float2 bd = float2(cos(ba), sin(ba));
                    float dd = JagDist(p, bd * 0.12, bd * bl, fb * 13.7 + boltSeed);
                    glowP = max(glowP, exp(-dd / 0.11));
                    coreP = max(coreP, exp(-(dd / 0.016) * (dd / 0.016)));
                }
                glowP *= bp;
                coreP *= bp;

                // the shockwave ring
                float rk = saturate((f - 0.8) / 8.2);
                float rr = 0.28 + 0.85 * (1.0 - (1.0 - rk) * (1.0 - rk));
                float rw0 = lerp(0.085, 0.018, rk);
                float rd = (r - rr) / rw0;
                float ringCore = exp(-rd * rd);
                float ringEdge = saturate(exp(-rd * rd / 3.2) - ringCore);
                float ringGlow = exp(-abs(r - rr) / 0.1) * 0.26;
                float ringK = step(0.8, f) * (1.0 - smoothstep(6.5, 9.0, f));

                // put together (premultiplied): rays, the star over them, its glow, the lightning, the ring on top
                float3 rgb = white * rays;
                float a = rays;
                rgb = rgb * (1.0 - starA) + starC * starA;
                a = a + starA * (1.0 - a);
                rgb += cyan * aura + white * flash * 0.9;
                a += aura * 0.6 + flash * 0.7;
                rgb = rgb * (1.0 - glowP * 0.62) + purple * glowP * 0.8 + white * coreP;
                a = a + glowP * 0.62 * (1.0 - a) + coreP * 0.8;
                rgb += (white * ringCore + lime * ringEdge * 1.1 + lime * ringGlow) * ringK;
                a += (ringCore * 0.95 + ringEdge * 0.85 + ringGlow * 0.5) * ringK;
                return float4(rgb, saturate(a));
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Burst((i.uv * 2.0 - 1.0) * _Quad);
            }
            ENDCG
        }
    }
}
