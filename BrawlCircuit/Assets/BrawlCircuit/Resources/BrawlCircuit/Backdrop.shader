// Painted stage backdrop: unlit texture, no fog, drawn behind everything.
Shader "BrawlCircuit/Backdrop"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Crowd ("Crowd band (v top, v bottom, hop)", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry-100" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float4 _Crowd;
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
                // a crowd band that hops up (cheering), easing out at its edges
                float w = smoothstep(_Crowd.y, _Crowd.y + 0.05, uv.y) * (1 - smoothstep(_Crowd.x - 0.05, _Crowd.x, uv.y));
                uv.y -= _Crowd.z * w;
                fixed4 c = tex2D(_MainTex, uv) * _Color;
                // beyond the picture (clamped edge pixels) darken gently instead of streaking brightly
                float2 o = max(max(-uv, uv - 1), 0);
                c.rgb *= lerp(0.5, 1, saturate(1 - (o.x + o.y) * 2.5));
                return c;
            }
            ENDCG
        }
    }
}
