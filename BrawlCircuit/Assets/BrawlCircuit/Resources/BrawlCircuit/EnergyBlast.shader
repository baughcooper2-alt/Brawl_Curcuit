// A thick energy blast out of a gun (EffectsView.BigBlast: Rick's laser gun, forward and up smash), in the style of the
// game's other Smash-like bursts. Its length is the move's reach (EffectsView measures it off the hitboxes), so it ends
// where the hits do: a pointed head of sharp spikes at the far end (the middle one the longest, the edges between them
// curving in, leaning out), sides edged with small sharp teeth, a white-hot core down the middle, bright green, darker at
// its edges, a soft glow round it and a starry flare at the muzzle. It shoots out in a frame and a half, holds, crackling,
// then thins and breaks up from the muzzle outward. Beats in 16ths of its life.
// Drawn on a quad along the shot: p.x from -_Back (behind the muzzle) to 1 (the far end of the reach, a little room past
// it for the glow), p.y across (-_Wid.._Wid), in units of the reach. _W0 / _W1: its half-width at the muzzle / the far
// end. _T 0..1 over its life, _Seed its teeth and spikes, _Hot / _Body / _Edge its colours.
Shader "BrawlCircuit/EnergyBlast"
{
    Properties
    {
        _T ("Life", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _Back ("Quad behind the muzzle", Float) = 0.15
        _Ahead ("Quad past the end", Float) = 1.08
        _Wid ("Quad half-width", Float) = 0.42
        _W0 ("Half-width at the muzzle", Float) = 0.14
        _W1 ("Half-width at the end", Float) = 0.26
        _Hot ("Core", Color) = (0.92,1,0.86,1)
        _Body ("Body", Color) = (0.38,1,0.3,1)
        _Edge ("Edge", Color) = (0.1,0.65,0.15,1)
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
            float _T, _Seed, _Back, _Ahead, _Wid, _W0, _W1;
            float4 _Hot, _Body, _Edge;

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

            float4 Over(float4 below, float3 c, float a)
            {
                return float4(below.rgb * (1.0 - a) + c * a, below.a + a * (1.0 - below.a));
            }

            // How far inside the blast p is (> 0 inside), for a blast reaching to x = 1 with half-widths w0 / w1: a body to
            // x = 0.72 edged with teeth, a head of five spikes from x = 0.7 (the middle one to x = 1), a rounded muzzle end.
            float Inside(float2 p, float w0, float w1, float seed)
            {
                float x = p.x;
                float ay = abs(p.y);
                float w = lerp(w0, w1, saturate(x / 0.7));
                float tooth = frac(x * 9.0 + Hash1(floor(x * 9.0) + seed) * 0.3);
                float teeth = w * 0.22 * pow(1.0 - abs(tooth - 0.5) * 2.0, 3.0) * step(0.06, x);
                float body = min(x, min(0.72 - x, w + teeth - ay));
                float head = -9.0;
                for (int i = 0; i < 5; i++)
                {
                    float fi = float(i);
                    float u0 = (fi + 0.5) / 5.0 * 2.0 - 1.0;
                    float yi = u0 * w1 * 0.9;
                    float len = 0.3 * lerp(1.0, 0.55, abs(u0)) * (0.82 + 0.18 * Hash1(fi * 5.7 + seed));
                    float wi = w1 * 0.6;
                    float yy = p.y - yi - u0 * 0.5 * max(x - 0.7, 0.0);
                    float sh = saturate(1.0 - abs(yy) / wi);
                    head = max(head, 0.7 + len * pow(sh, 1.4) - x);
                }
                head = min(head, min(x - 0.64, w1 * 1.05 + 0.5 * max(x - 0.7, 0.0) - ay));
                float cap = w0 * 1.1 - length(p);
                return max(max(body, head), cap);
            }

            float4 Blast(float2 p)
            {
                float f = _T * 16.0;
                // shooting out over the first frame and a half
                float front = 1.0 - pow(1.0 - saturate(f / 1.5), 2.0);
                float2 q = float2(p.x / max(front, 0.05), p.y);
                // thinning, then breaking up from the muzzle outward
                float thin = 1.0 - 0.65 * smoothstep(6.0, 15.0, f);
                float flick = 1.0 + 0.06 * sin(f * 9.0);
                float ins = Inside(q, _W0 * thin * flick, _W1 * thin * flick, _Seed);
                float aa = max(fwidth(p.x) * 1.5, 0.002);
                float shape = smoothstep(-aa, aa, ins);
                float cut = smoothstep(7.0, 14.0, f) * 0.85;
                float pieces = frac(q.x * 5.0 - f * 0.35 + Hash1(floor(q.x * 5.0) + _Seed) * 0.4);
                float gap = smoothstep(8.0, 13.0, f) * 0.45;
                float a = shape * step(cut, q.x) * step(gap, pieces) * (1.0 - smoothstep(11.0, 16.0, f)) * smoothstep(0.0, 0.35, front);
                // colour: white-hot down the middle, green, darker at the edges
                float w = lerp(_W0, _W1, saturate(q.x)) * thin;
                float core = 1.0 - saturate(abs(p.y) / max(w * 0.55, 0.001));
                float edgeK = 1.0 - smoothstep(0.0, w * 0.35, ins);
                float3 c = lerp(_Body.rgb, _Edge.rgb, edgeK * 0.75);
                c = lerp(c, _Hot.rgb, smoothstep(0.25, 0.85, core) * (1.0 - smoothstep(4.0, 12.0, f) * 0.5));
                float4 o = float4(0.0, 0.0, 0.0, 0.0);
                float glow = exp(-max(-ins, 0.0) / 0.035) * (1.0 - shape) * 0.6 * front * (1.0 - smoothstep(6.0, 14.0, f));
                o.rgb += _Body.rgb * glow;
                o.a += glow * 0.5;
                o = Over(o, c, a);
                // the flare at the muzzle
                float r = length(p);
                float ang = atan2(p.y, p.x);
                float star = (0.06 + 0.08 * pow(abs(cos(ang * 3.0)), 6.0)) * (1.0 - smoothstep(0.0, 4.0, f)) - r;
                float sa = smoothstep(-aa, aa, star);
                o = Over(o, lerp(_Body.rgb, _Hot.rgb, 0.7), sa);
                return o;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Blast(float2(lerp(-_Back, _Ahead, i.uv.x), (i.uv.y * 2.0 - 1.0) * _Wid));
            }
            ENDCG
        }
    }
}
