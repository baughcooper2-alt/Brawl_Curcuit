// Shield bubble (as in Smash Ultimate), drawn on a quad facing the camera in front of the fighter (FighterView sizes and
// drives it). Everything is in units of the bubble's radius from its centre.
//   * The fill: the player's colour, see-through and lighter in the middle, deeper toward the edge, its shade pulsing
//     darker and lighter; a white haze just inside the edge and a soft shine up to the right.
//   * The rim: a bright white ring all round with a glow spilling outside it. Two brighter stretches of it travel round
//     the edge (the white ring "rotating"), so the energy seems to pulse round it.
//   * Lightning: up to two quick jagged streaks crackling over its face (_Bolt0 / _Bolt1: their ends, their seed, age,
//     life and bow, their colour: white-blue, red-orange or green, picked by FighterView).
//   * Going up (_Intro: frames since): a smaller bubble swells inside it out to its edge (3.5 frames), then a white ring
//     pulses on outward (3 frames more); the glow round it all is bright white and wider for the first 2-3 frames.
//   * Hit (_Static): the inside turns to bright static in the bubble's colour while the blow's freeze lasts.
//   * Chipped (_Chip / _ChipR): a shiny ring left where its edge was before a hit shrank it.
// Premultiplied alpha: the glows add light, the fill tints what's behind it.
Shader "BrawlCircuit/ShieldBubble"
{
    Properties
    {
        _Color ("Color", Color) = (1,0.3,0.3,1)
        _Quad ("Quad half-size (radii)", Float) = 1.6
        _T ("Time (frames)", Float) = 0
        _Intro ("Frames since it went up", Float) = 99
        _Static ("Static", Range(0,1)) = 0
        _Seed ("Static seed", Float) = 0
        _ChipR ("Chip ring radius (radii)", Float) = 1
        _Chip ("Chip ring", Range(0,1)) = 0
        _Fade ("Fade", Range(0,1)) = 1
        _Bolt0 ("Bolt 0: from xy, to zw", Vector) = (0,0,0,0)
        _Bolt0P ("Bolt 0: seed, age, life, bow", Vector) = (0,99,8,0)
        _Bolt0C ("Bolt 0 colour", Color) = (1,1,1,1)
        _Bolt1 ("Bolt 1: from xy, to zw", Vector) = (0,0,0,0)
        _Bolt1P ("Bolt 1: seed, age, life, bow", Vector) = (0,99,8,0)
        _Bolt1C ("Bolt 1 colour", Color) = (1,1,1,1)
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
            float4 _Color, _Bolt0, _Bolt0P, _Bolt0C, _Bolt1, _Bolt1P, _Bolt1C;
            float _Quad, _T, _Intro, _Static, _Seed, _ChipR, _Chip, _Fade;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // CORE BEGIN (tools/shader-preview converts this part to GLSL: float literals only)
            float Hash1(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float Hash2(float2 q) { return frac(sin(dot(q, float2(127.1, 311.7))) * 43758.5453); }

            // A jagged lightning streak from ab.xy to ab.zw. prm: seed, age (frames), life (frames), bow (how far it
            // curves, sideways). Returns its white core and its coloured glow.
            float2 Bolt(float2 p, float4 ab, float4 prm)
            {
                float age = prm.y, life = prm.z;
                if (age >= life || age < 0.0) return float2(0.0, 0.0);
                float2 a = ab.xy;
                float2 d = ab.zw - ab.xy;
                float len = max(length(d), 0.001);
                float2 u = d / len;
                float2 n = float2(-u.y, u.x);
                float2 q = p - a;
                float s = dot(q, u) / len;
                float h = dot(q, n);
                float reach = saturate(age / 1.5 + 0.3); // it shoots out to its end in a frame or so
                float seed = prm.x + floor(age * 0.5) * 7.31; // re-kinks every other frame: it crackles
                float k1 = s * 7.0;
                float j1 = lerp(Hash1(floor(k1) + seed), Hash1(floor(k1) + 1.0 + seed), frac(k1)) - 0.5;
                float k2 = s * 19.0;
                float j2 = lerp(Hash1(floor(k2) + seed * 3.7), Hash1(floor(k2) + 1.0 + seed * 3.7), frac(k2)) - 0.5;
                float off = prm.w * 4.0 * s * (1.0 - s) + (j1 * 0.17 + j2 * 0.05) * len;
                float dist = abs(h - off);
                float ends = smoothstep(-0.04, 0.05, s) * (1.0 - smoothstep(reach - 0.08, reach + 0.01, s));
                float fade = 1.0 - smoothstep(life * 0.5, life, age);
                float flick = frac(age * 0.5) < 0.5 ? 1.0 : 0.6;
                float k = ends * fade * flick;
                float core = exp(-(dist / 0.014) * (dist / 0.014)) * k;
                float glow = exp(-dist / 0.05) * k;
                return float2(core, glow);
            }

            float4 Bubble(float2 p)
            {
                float d = length(p);
                float aa = max(fwidth(d), 0.002);
                float3 c = _Color.rgb;
                float pulse = 0.5 + 0.5 * sin(_T * 6.2832 / 34.0);
                float3 deep = c * lerp(0.42, 0.74, pulse);
                float3 light = lerp(c, float3(1.0, 1.0, 1.0), lerp(0.12, 0.34, pulse));

                // the bright stretches travelling round the rim
                float ang = atan2(p.y, p.x);
                float spin = _T * 0.075;
                float h1 = pow(0.5 + 0.5 * cos(ang - spin), 6.0);
                float h2 = pow(0.5 + 0.5 * cos(ang + spin * 0.55 + 2.4), 8.0) * 0.75;
                float hl = h1 + h2;

                // going up
                float f = _Intro;
                float grow = saturate(f / 3.5);
                float ri = lerp(0.4, 1.0, 1.0 - (1.0 - grow) * (1.0 - grow));
                float introK = 1.0 - grow;
                float aura = (0.55 + 0.45 * saturate(f)) * (1.0 - smoothstep(3.0, 7.0, f));
                float pr = 1.0 + 0.4 * saturate((f - 3.5) / 3.0);
                float pa = f >= 3.5 ? 1.0 - saturate((f - 3.5) / 3.0) : 0.0;

                // the fill
                float e = saturate((d - 0.12) / 0.8);
                float3 fill = lerp(light, deep, pow(e, 1.3));
                fill *= 1.0 - 0.22 * saturate(dot(p, float2(-0.62, -0.5))); // a little deeper away from the light
                float fa = lerp(0.46, 0.86, pow(e, 1.4));
                float haze = smoothstep(0.7, 0.99, d) * (0.22 + 0.4 * hl);
                fill = lerp(fill, float3(1.0, 1.0, 1.0), haze);
                fa = max(fa, haze * 0.9);
                // the inner bubble swelling out as it goes up: denser inside it, the rest faint until it gets there
                float innerIn = 1.0 - smoothstep(ri - 0.03, ri + 0.03, d);
                fa *= lerp(1.0, lerp(0.6, 1.15, innerIn), introK);
                fill = lerp(fill, float3(1.0, 1.0, 1.0), aura * 0.5);

                // static, while a blow's freeze lasts
                float2 g = floor(p * float2(34.0, 62.0));
                float sd = floor(_Seed);
                float nA = Hash2(g + float2(sd * 13.17, sd * 5.31));
                float nR = Hash2(float2(g.y * 1.7, sd * 7.3));
                float nz = saturate(nA * 0.85 + nR * 0.4 - 0.15);
                float3 stat = lerp(c * 0.26, lerp(c, float3(1.0, 1.0, 1.0), 0.85), smoothstep(0.14, 0.55, nz));
                fill = lerp(fill, stat, _Static);
                fa = lerp(fa, 0.94, _Static);

                float inside = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, d);
                float3 rgb = fill * fa;
                float a = fa;
                // the shine
                float2 sp = p - float2(0.4, 0.43);
                float shine = exp(-dot(sp, sp) / 0.016) * (1.0 - 0.6 * _Static);
                rgb += float3(1.0, 1.0, 1.0) * shine * 0.8;
                a += shine * 0.45;
                // the inner bubble's edge
                float ir = exp(-((d - ri) / 0.03) * ((d - ri) / 0.03)) * introK;
                rgb += float3(1.0, 1.0, 1.0) * ir;
                a += ir * 0.8;
                // lightning
                float2 b0 = Bolt(p, _Bolt0, _Bolt0P);
                float2 b1 = Bolt(p, _Bolt1, _Bolt1P);
                rgb += lerp(_Bolt0C.rgb, float3(1.0, 1.0, 1.0), 0.8) * b0.x + _Bolt0C.rgb * b0.y * 0.9;
                rgb += lerp(_Bolt1C.rgb, float3(1.0, 1.0, 1.0), 0.8) * b1.x + _Bolt1C.rgb * b1.y * 0.9;
                a += saturate(b0.x + b0.y * 0.5) + saturate(b1.x + b1.y * 0.5);
                rgb *= inside;
                a *= inside;

                // the rim and its glow
                float w = 0.02 + 0.03 * hl + 0.035 * aura + 0.03 * _Static;
                float rimD = (d - 0.985) / w;
                float rim = exp(-rimD * rimD) * (0.75 + 0.8 * hl + 0.6 * aura + 0.5 * _Static);
                float haloW = 0.07 + 0.06 * hl + 0.3 * aura;
                float halo = (d > 0.985 ? exp(-(d - 0.985) / haloW) : 0.0) * (0.5 + 0.45 * hl + 0.7 * aura);
                float3 haloC = lerp(c, float3(1.0, 1.0, 1.0), 0.72 + 0.28 * aura);
                rgb += float3(1.0, 1.0, 1.0) * rim + haloC * halo;
                a += rim * 0.9 + halo * 0.55;
                // the white ring pulsing out once the inner bubble reaches the rim
                float pd = (d - pr) / 0.035;
                float pring = exp(-pd * pd) * pa + exp(-abs(d - pr) / 0.08) * pa * 0.35;
                rgb += float3(1.0, 1.0, 1.0) * pring;
                a += pring * 0.8;
                // the shiny ring left where the edge was before a hit shrank it
                float cw = 0.018 + 0.03 * (1.0 - _Chip);
                float cd = (d - _ChipR) / cw;
                float chip = (exp(-cd * cd) + exp(-abs(d - _ChipR) / 0.05) * 0.3) * _Chip;
                rgb += lerp(c, float3(1.0, 1.0, 1.0), 0.8) * chip;
                a += chip * 0.85;
                return float4(rgb, saturate(a)) * _Fade;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Bubble((i.uv * 2.0 - 1.0) * _Quad);
            }
            ENDCG
        }
    }
}
