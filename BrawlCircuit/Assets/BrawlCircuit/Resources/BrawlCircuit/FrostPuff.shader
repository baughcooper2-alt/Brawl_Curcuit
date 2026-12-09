// A clump of frost (EffectsView.FrostClump: Frozone's frosty mist and the frost under his up special), like Smash
// Ultimate's blizzard: a lumpy cloud, bright white in the middle (blown out), a pale blue aura toward its edges, a light
// misty grey haze spilling round the outside. As it ages it breaks up: holes eat into it and it comes apart into smaller
// and smaller lumps that shrink away (_Break: how far along that is, 0..1), the grey haze thinning last.
// Drawn on a quad, p in -1.5..1.5 (the clump's body about radius 1). _T 0..1 over its life (it swells a little), _Seed its
// lumps, _Alpha a fade.
Shader "BrawlCircuit/FrostPuff"
{
    Properties
    {
        _T ("Life", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _Break ("Break up", Range(0,1)) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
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
            float _T, _Seed, _Break, _Alpha;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // CORE BEGIN
            float Hash2(float2 q) { return frac(sin(dot(q, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 q)
            {
                float2 i = floor(q);
                float2 f = frac(q);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1.0, 0.0)), f.x), lerp(Hash2(i + float2(0.0, 1.0)), Hash2(i + float2(1.0, 1.0)), f.x), f.y);
            }

            float Fbm(float2 q)
            {
                return Noise(q) * 0.55 + Noise(q * 2.1 + 3.7) * 0.3 + Noise(q * 4.3 + 9.1) * 0.15;
            }

            float4 Frost(float2 p)
            {
                float2 s = float2(_Seed * 1.37, _Seed * 0.71);
                float swell = 1.0 + 0.18 * _T;
                float2 q = p / swell;
                float r = length(q);
                // the lumpy body: a ball with lumps round its edge
                float lump = Fbm(q * 1.3 + s) - 0.5;
                float body = 1.0 - r * 1.05 + lump * 1.1;
                // breaking up: holes eating in (smaller lumps as they go), the lumps that are left shrinking
                float holes = smoothstep(0.32, 0.68, Noise(q * (1.7 + 1.6 * _Break) + s * 1.9 + float2(0.0, _T * 0.6)) * 0.75 + Noise(q * 3.4 + s) * 0.25);
                float dens = body - _Break * (0.25 + 1.6 * (1.0 - holes));
                float aa = max(fwidth(dens) * 1.2, 0.01);
                float core = smoothstep(0.32, 0.55, dens);
                float edge = smoothstep(0.0 - aa, 0.12 + aa, dens);
                // colours: blown-out white in the middle, a pale blue aura toward the edge
                float3 c = lerp(float3(0.62, 0.84, 1.0), float3(1.0, 1.0, 1.0), core);
                float a = edge * lerp(0.72, 1.0, core);
                // the misty grey haze round the outside (thinner as it breaks up, lasting longest)
                float hazeD = 1.25 - r + lump * 0.9;
                float haze = smoothstep(0.0, 0.5, hazeD) * (1.0 - edge) * 0.38 * (1.0 - _Break * 0.6);
                float4 o = float4(float3(0.78, 0.8, 0.86) * haze, haze);
                o = float4(o.rgb * (1.0 - a) + c * a, o.a + a * (1.0 - o.a));
                return o * _Alpha;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Frost((i.uv * 2.0 - 1.0) * 1.5);
            }
            ENDCG
        }
    }
}
