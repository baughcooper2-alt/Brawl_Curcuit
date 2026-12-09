// A living stage's painting (LivingStage): the far canvas behind everything (opaque) and the cut-out layers standing
// in front of it (see-through, soft edged). Unlit, no fog. Its effects mask (_FxTex, the same canvas) brings the
// painting to life: red = leaves and branches that sway in the wind (harder in a gust, the gusts rolling across the
// picture), green = falling water that pours down (the painting flows through itself, two phases cross-faded, white
// streaks running down it), blue = water that ripples and glints.
Shader "BrawlCircuit/StageCanvas"
{
    Properties
    {
        _MainTex ("Painting", 2D) = "white" {}
        _FxTex ("Effects mask (r sway, g fall, b ripple)", 2D) = "black" {}
        _NoiseTex ("Noise", 2D) = "gray" {}
        _Wind ("Wind (0 calm .. 1 gusting)", Float) = 0.6
        _Sway ("Sway (uv)", Float) = 0.0016
        _Flow ("Falling water's pour (uv a cycle)", Float) = 0.035
        _Fade ("Opacity", Float) = 1
        _Tint ("Tint", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Toggle] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry-100" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _FxTex, _NoiseTex;
            float4 _MainTex_ST;
            float _Wind, _Sway, _Flow, _Fade;
            fixed4 _Tint;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float4 fx = tex2D(_FxTex, uv);
                float t = _Time.y;
                // leaves: a sway that's stronger as a gust rolls through (left to right across the picture)
                float gust = 0.45 + 0.55 * saturate(0.5 + 0.5 * sin(t * 0.8 - uv.x * 6.0));
                float sway = sin(t * 2.3 + uv.y * 37.0 + uv.x * 19.0) * 0.6 + sin(t * 4.1 + uv.x * 61.0 + uv.y * 13.0) * 0.4;
                float wind = _Wind * gust;
                uv.x += fx.r * (sway + 0.6 * wind) * wind * _Sway;
                uv.y += fx.r * sin(t * 3.1 + uv.x * 47.0) * wind * _Sway * 0.35;
                // water: slow ripples
                uv += fx.b * float2(sin(t * 1.3 + uv.y * 420.0), sin(t * 1.7 + uv.x * 260.0)) * float2(0.0007, 0.00045);
                fixed4 c;
                if (fx.g > 0.02)
                {
                    // falling water: two phases of the painting sliding down, each faded out as it wraps
                    float p0 = frac(t * 0.55), p1 = frac(t * 0.55 + 0.5);
                    float n = tex2D(_NoiseTex, float2(uv.x * 9.0, uv.y * 2.0)).r - 0.5;
                    float2 d0 = float2(n * 0.002, p0 * _Flow) * fx.g, d1 = float2(-n * 0.002, p1 * _Flow) * fx.g;
                    fixed4 c0 = tex2D(_MainTex, uv + d0), c1 = tex2D(_MainTex, uv + d1);
                    c = lerp(c0, c1, abs(1 - 2 * p0));
                    // white streaks pouring down it
                    float s = tex2D(_NoiseTex, float2(uv.x * 70.0, uv.y * 5.0 + t * 1.6)).r;
                    float s2 = tex2D(_NoiseTex, float2(uv.x * 140.0 + 0.3, uv.y * 9.0 + t * 2.3)).r;
                    c.rgb += fx.g * (smoothstep(0.62, 0.9, s) * 0.22 + smoothstep(0.7, 0.95, s2) * 0.16);
                }
                else c = tex2D(_MainTex, uv);
                // glints on water
                float g = tex2D(_NoiseTex, float2(i.uv.x * 90.0 + t * 0.05, i.uv.y * 30.0 - t * 0.03)).r;
                c.rgb += fx.b * smoothstep(0.86, 0.97, g) * 0.35;
                c *= _Tint;
                c.a *= _Fade;
                return c;
            }
            ENDCG
        }
    }
}
