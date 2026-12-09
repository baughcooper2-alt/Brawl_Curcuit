// A sharp star burst (EffectsView.SpikeStarFx: Cuphead's finger-gun bursts, his charge shot's pulsing star): _Points sharp
// points of uneven length round a middle, the edges between them curving in (pow _Sharp), white in the middle turning to
// _Edge toward its rim, a soft _Edge glow round it. _Inner: how far out the curves between the points come (0..1 of the
// longest point). Drawn on a quad, p in -1..1; _Alpha fades it, _Seed varies the points, _Rot turns them.
Shader "BrawlCircuit/SpikeStar"
{
    Properties
    {
        _Points ("Points", Float) = 8
        _Sharp ("Sharpness", Float) = 2.2
        _Inner ("Inner radius", Float) = 0.32
        _Vary ("Point length variation", Range(0,1)) = 0.35
        _Core ("Core", Color) = (1,1,1,1)
        _Edge ("Edge", Color) = (0.5,0.9,1,1)
        _EdgeW ("Edge width", Range(0,1)) = 0.35
        _Glow ("Glow", Range(0,2)) = 0.6
        _Alpha ("Alpha", Range(0,1)) = 1
        _Seed ("Seed", Float) = 0
        _Rot ("Turn", Float) = 0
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
            #include "UnityCG.cginc"
            float4 _Core, _Edge;
            float _Points, _Sharp, _Inner, _Vary, _EdgeW, _Glow, _Alpha, _Seed, _Rot;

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

            float4 Star(float2 p)
            {
                float r = length(p);
                float ang = atan2(p.y, p.x) + _Rot;
                float sec = (ang / 6.2832 + 0.5) * _Points;
                float idx = floor(sec);
                float tri = 1.0 - abs(frac(sec) - 0.5) * 2.0;
                float L = 1.0 - _Vary * Hash1(fmod(idx, _Points) + _Seed);
                float R = 0.9 * (_Inner + (L - _Inner) * pow(tri, _Sharp));
                float aa = max(fwidth(r) * 1.2, 0.004);
                float inside = smoothstep(-aa, aa, R - r);
                float rel = r / max(R, 0.001);
                float3 c = lerp(_Core.rgb, _Edge.rgb, smoothstep(1.0 - _EdgeW, 1.0, rel));
                float glow = exp(-max(r - R, 0.0) / 0.08) * (1.0 - inside) * 0.5 * _Glow;
                float3 rgb = c * inside + _Edge.rgb * glow;
                float a = saturate(inside + glow * 0.6);
                return float4(rgb, a) * _Alpha;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Star(i.uv * 2.0 - 1.0);
            }
            ENDCG
        }
    }
}
