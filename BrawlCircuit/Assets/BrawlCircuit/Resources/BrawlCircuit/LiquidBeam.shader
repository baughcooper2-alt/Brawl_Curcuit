// Cuphead's Energy Beam (EffectsView: his Super), as in his game: a liquid white stream straight ahead out of his cup, an
// opaque white core with wavy edges inside a wider, see-through white layer whose edges wave too, both flowing forward,
// narrow at the cup and opening out a little way along, a faint blue-grey line round the core. Drawn on a long quad:
// p.x 0 (the cup) to 1 (its end), p.y -1..1 across. _Len: its length in world units (the waves keep their size whatever
// the length), _W: its half-width there, _T: time (frames), _Alpha: fading in and out.
Shader "BrawlCircuit/LiquidBeam"
{
    Properties
    {
        _Len ("Length", Float) = 600
        _W ("Half width", Float) = 20
        _T ("Time", Float) = 0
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
            float _Len, _W, _T, _Alpha;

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

            float Noise1(float x)
            {
                float i = floor(x);
                float f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(Hash1(i), Hash1(i + 1.0), f);
            }

            float4 Beam(float2 p)
            {
                float xw = p.x * _Len;                 // world units from the cup
                float yw = p.y * _W;                   // world units across
                float flow = xw * 0.016 - _T * 0.2;    // the waves flow forward
                float fine = xw * 0.05 - _T * 0.6;
                float open = 0.35 + 0.65 * smoothstep(0.0, 70.0, xw);
                // the outer, see-through layer
                float wo = _W * open * (0.8 + 0.2 * Noise1(flow + 3.1));
                float top = wo * (0.88 + 0.16 * Noise1(flow * 1.9 + 11.0) + 0.04 * Noise1(fine + 2.0));
                float bot = wo * (0.88 + 0.16 * Noise1(flow * 1.9 + 27.0) + 0.04 * Noise1(fine + 8.0));
                float outer = yw > 0.0 ? top - yw : bot + yw;
                // the opaque core
                float wi = _W * open * (0.42 + 0.16 * Noise1(flow * 1.3 + 7.7));
                float ci = yw > 0.0 ? wi * (0.82 + 0.3 * Noise1(flow * 2.6 + 5.0) + 0.06 * Noise1(fine * 1.3 + 4.0)) - yw
                                    : wi * (0.82 + 0.3 * Noise1(flow * 2.6 + 9.0) + 0.06 * Noise1(fine * 1.3 + 6.0)) + yw;
                float aa = max(fwidth(yw) * 1.2, 0.3);
                float so = smoothstep(-aa, aa, outer);
                float sc = smoothstep(-aa, aa, ci);
                float ink = (1.0 - smoothstep(0.0, aa * 2.5, abs(ci))) * 0.6;
                float inkO = (1.0 - smoothstep(0.0, aa * 2.0, abs(outer))) * 0.35;
                float3 rgb = lerp(float3(0.97, 0.98, 1.0), float3(0.7, 0.78, 0.88), inkO) * so * 0.5;
                float a = so * (0.5 + inkO * 0.3);
                rgb = rgb * (1.0 - sc) + float3(1.0, 1.0, 1.0) * sc;
                a = a + sc * (1.0 - a);
                rgb = lerp(rgb, float3(0.72, 0.8, 0.9), ink * sc);
                // a soft fade in at the cup, a rounded end
                float ends = smoothstep(0.0, 6.0, xw) * (1.0 - smoothstep(_Len - 30.0, _Len, xw));
                return float4(rgb, a) * ends * _Alpha;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Beam(float2(i.uv.x, i.uv.y * 2.0 - 1.0));
            }
            ENDCG
        }
    }
}
