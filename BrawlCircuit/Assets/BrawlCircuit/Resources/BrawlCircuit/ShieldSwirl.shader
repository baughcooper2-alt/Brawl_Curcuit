// A blow landing on a shield (EffectsView.ShieldImpact): in place of the attacker's hit mark, a swirling white circle
// where it struck. It opens as a soft cyan-white whirl of two curling arms round a bright eye, turning; as the blow's
// freeze runs out the arms thin to white rings round the eye and it fades. Drawn on a quad, p in -1..1; _T 0..1 over its
// life, _Spin its turn, _Color the faint tint it starts with.
Shader "BrawlCircuit/ShieldSwirl"
{
    Properties
    {
        _T ("Life", Range(0,1)) = 0
        _Spin ("Spin", Float) = 0
        _Color ("Tint", Color) = (0.65,0.9,1,1)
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
            float4 _Color;
            float _T, _Spin;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // CORE BEGIN
            float4 Swirl(float2 p)
            {
                float t = _T;
                float r = length(p);
                float ang = atan2(p.y, p.x);
                // two arms curling in to the eye
                float w = lerp(0.26, 0.09, smoothstep(0.0, 0.7, t));
                float ph = ang / 6.2832 * 2.0 + log(r + 0.04) * 0.9 - _Spin;
                float band = frac(ph) - 0.5;
                float arm = exp(-(band / w) * (band / w));
                arm *= smoothstep(0.1, 0.24, r) * (1.0 - smoothstep(0.62, 0.86, r));
                arm *= 1.0 - smoothstep(0.35, 0.8, t) * 0.75; // unwinding into the rings
                // the eye, and the rings that take over from the arms
                float eye = exp(-(r / 0.2) * (r / 0.2));
                float ringK = smoothstep(0.15, 0.45, t);
                float r1 = (r - lerp(0.3, 0.36, t)) / 0.035;
                float r2 = (r - lerp(0.72, 0.86, t)) / lerp(0.06, 0.03, t);
                float gaps = 0.55 + 0.45 * cos(ang * 2.0 + _Spin * 6.2832 * 0.7);
                float rings = (exp(-r1 * r1) * gaps + exp(-r2 * r2) * (0.7 + 0.3 * gaps)) * ringK;
                // a soft disc of light under it while it's fresh
                float glow = (exp(-r * 2.6) * 0.45 + (1.0 - smoothstep(0.62, 0.9, r)) * 0.4) * (1.0 - smoothstep(0.0, 0.55, t));
                float3 col = lerp(_Color.rgb, float3(1.0, 1.0, 1.0), smoothstep(0.05, 0.45, t) * 0.7 + 0.3);
                float lit = saturate(arm + eye + rings);
                float fade = smoothstep(0.0, 0.06, t) * (1.0 - smoothstep(0.72, 1.0, t));
                float3 rgb = (col * lit + _Color.rgb * glow) * fade;
                float a = saturate(lit * 0.9 + glow * 0.5) * fade;
                return float4(rgb, a);
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Swirl(i.uv * 2.0 - 1.0);
            }
            ENDCG
        }
    }
}
