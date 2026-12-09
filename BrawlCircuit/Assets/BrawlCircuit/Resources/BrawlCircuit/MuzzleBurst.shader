// A gun's blast out of the barrel (EffectsView.MuzzleBurst: Donny's shotgun and sniper), in the style of the game's other
// Smash-like bursts: a sharp yellow blast of spikes thrown out of the muzzle, their points sharp and the edges between them
// curving in, a white-hot heart along the middle, orange-yellow at its edges and a soft yellow glow round it, a short flare
// back over the gun. Its beats are counted in 10ths of its life: it bursts out in a frame and a half, its spikes run on a
// little further and thin, it comes away from the muzzle and breaks up into shrinking pieces, gone by frame 10.
// Drawn on a quad along the shot: p.x from -_Back (behind the muzzle) to _Len (ahead), p.y across (-_Wid.._Wid), in units
// of the blast's size. _Spread: the half angle the spikes fan over; _Count: how many; _Stretch: how far it's drawn out
// along the shot (1: the shotgun's wide blast; more: the sniper's long one). _T 0..1 over its life, _Seed its spikes.
Shader "BrawlCircuit/MuzzleBurst"
{
    Properties
    {
        _T ("Life", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _Spread ("Half angle (radians)", Float) = 0.7
        _Count ("Spikes", Float) = 9
        _Stretch ("Drawn out along the shot", Float) = 1
        _Back ("Quad behind the muzzle", Float) = 0.35
        _Len ("Quad ahead", Float) = 1.6
        _Wid ("Quad half-width", Float) = 1.1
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
            float _T, _Seed, _Spread, _Count, _Stretch, _Back, _Len, _Wid;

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

            // the star's edge at angle ph (0: along the shot): count spikes fanned over -spread..spread, shorter toward the
            // sides, a shorter one between each two, stubs off the sides and a flare back over the gun
            float StarR(float ph, float sharp, float seed)
            {
                float sec = (ph + _Spread) / (2.0 * _Spread) * _Count;
                float idx = floor(sec);
                float tri = 1.0 - abs(frac(sec) - 0.5) * 2.0;
                float inFan = step(0.0, sec) * step(sec, _Count);
                float mid = 1.0 - abs((idx + 0.5) / _Count * 2.0 - 1.0);
                float L = (0.6 + 0.4 * Hash1(idx + seed)) * lerp(0.55, 1.0, mid);
                float sec2 = sec + 0.5;
                float tri2 = 1.0 - abs(frac(sec2) - 0.5) * 2.0;
                float L2 = (0.22 + 0.18 * Hash1(floor(sec2) * 3.3 + seed)) * lerp(0.5, 1.0, mid);
                float spikes = inFan * max(L * pow(tri, sharp), L2 * pow(tri2, sharp));
                float side = 0.14 * exp(-pow((abs(ph) - _Spread - 0.35) / 0.22, 2.0)) + 0.1 * exp(-pow((abs(ph) - 3.14159) / 0.3, 2.0));
                return 0.26 + max(spikes, side);
            }

            float4 Muzzle(float2 p)
            {
                float f = _T * 10.0;
                float2 q = float2(p.x / _Stretch, p.y); // (the sniper's: drawn out along the shot)
                float r = length(q);
                float ph = atan2(q.y, q.x);
                float sharp = lerp(0.9, 2.2, saturate(f / 6.0));
                float grow = 1.0 - pow(1.0 - saturate(f / 1.5), 2.0);
                float scale = grow * (1.0 + 0.2 * saturate((f - 1.5) / 5.0));
                float R = scale * StarR(ph, sharp, _Seed);
                float inside = R - r;
                float aa = max(fwidth(r), 0.003);
                float shape = smoothstep(-aa, aa, inside);
                // it comes away from the muzzle and breaks up into shrinking pieces
                float rel = r / max(R, 0.001);
                float cut = saturate((f - 2.5) / 4.0) * 0.8;
                float pieces = frac(rel * 2.2 - f * 0.3 + Hash1(floor(ph * 6.0) * 4.7 + _Seed) * 0.6);
                float gap = smoothstep(3.5, 6.5, f) * 0.5;
                float a = shape * step(cut, rel) * step(gap, pieces) * (1.0 - smoothstep(5.5, 10.0, f));
                // white-hot at the heart and down the middle, yellow, orange-yellow at the edges
                float heart = saturate(1.0 - rel);
                float3 c = lerp(float3(1.0, 0.6, 0.1), float3(1.0, 0.88, 0.22), smoothstep(0.0, 0.3, heart));
                c = lerp(c, float3(1.0, 1.0, 0.88), smoothstep(0.4, 0.8, heart) * (1.0 - smoothstep(2.0, 5.0, f) * 0.6));
                float4 o = float4(0.0, 0.0, 0.0, 0.0);
                // a soft yellow glow round it (outside it only)
                float glow = exp(-max(-inside, 0.0) / 0.1) * (1.0 - shape) * 0.55 * grow * (1.0 - smoothstep(3.0, 8.0, f));
                o.rgb += float3(1.0, 0.8, 0.22) * glow;
                o.a += glow * 0.5;
                o = Over(o, c, a);
                // the flash at the muzzle
                float fl = exp(-dot(q, q) / 0.04) * (1.0 - smoothstep(0.0, 2.0, f));
                o.rgb += float3(1.0, 1.0, 0.95) * fl;
                o.a = saturate(o.a + fl * 0.7);
                return o;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Muzzle(float2(lerp(-_Back, _Len, i.uv.x), (i.uv.y * 2.0 - 1.0) * _Wid));
            }
            ENDCG
        }
    }
}
