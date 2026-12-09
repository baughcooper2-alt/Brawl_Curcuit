// Cuphead's boomerang shot (ProjectilesView: his back air's roundabout): a glowing ring, almost closed (a gap of _Gap of
// the way round, its ends tapering), light mint white along its inside turning to deeper mint at its outer edge, a soft
// mint glow inside and out. Drawn on a quad, p in -1..1; the quad turns to spin it.
Shader "BrawlCircuit/GapRing"
{
    Properties
    {
        _Gap ("Gap", Range(0,0.5)) = 0.15
        _R ("Radius", Float) = 0.62
        _W ("Half thickness", Float) = 0.12
        _Core ("Inside", Color) = (0.9,1,0.95,1)
        _Body ("Body", Color) = (0.45,1,0.75,1)
        _Edge ("Outer edge", Color) = (0.15,0.8,0.55,1)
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
            #include "UnityCG.cginc"
            float4 _Core, _Body, _Edge;
            float _Gap, _R, _W, _Alpha;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // CORE BEGIN
            float4 Ring(float2 p)
            {
                float r = length(p);
                float a01 = atan2(p.y, p.x) / 6.2832 + 0.5; // 0..1 round
                // the gap sits at 0 / 1; the ends taper over a little way
                float along = (a01 - _Gap * 0.5) / (1.0 - _Gap);
                float onArc = step(0.0, along) * step(along, 1.0);
                float taper = smoothstep(0.0, 0.07, along) * smoothstep(0.0, 0.07, 1.0 - along);
                float w = _W * (0.35 + 0.65 * taper);
                float d = (r - _R) / max(w, 0.001); // -1 inside edge, 1 outer edge
                float aa = max(fwidth(r) * 1.5 / max(w, 0.001), 0.02);
                float band = (1.0 - smoothstep(1.0 - aa, 1.0 + aa, abs(d))) * onArc;
                float3 c = lerp(_Core.rgb, _Body.rgb, smoothstep(-0.8, 0.2, d));
                c = lerp(c, _Edge.rgb, smoothstep(0.35, 1.0, d));
                float glow = exp(-abs(r - _R) / 0.13) * (0.45 + 0.35 * onArc * taper) * (1.0 - band);
                float inner = exp(-(_R - r) / 0.25) * step(r, _R) * 0.12;
                float3 rgb = c * band + _Body.rgb * (glow + inner);
                float a = saturate(band + (glow + inner) * 0.6);
                return float4(rgb, a) * _Alpha;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Ring(i.uv * 2.0 - 1.0);
            }
            ENDCG
        }
    }
}
