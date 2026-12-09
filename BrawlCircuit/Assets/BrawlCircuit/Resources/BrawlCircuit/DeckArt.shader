// A stage's painted ground (StageView.BuildDeckArt): a transparent picture of the floor the fighters stand on (the
// Hidden Leaf courtyard, the Country Side island), unlit, cut out where it's see-through so it sorts with the fighters by
// depth. Below the bottom of the picture its last rows carry on, darkening into the ground.
Shader "BrawlCircuit/DeckArt"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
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
            float _Cutoff;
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
                float below = max(0, -uv.y); // under the picture: its bottom rows carried on, darker the deeper
                uv.y = max(uv.y, 0.002);
                fixed4 c = tex2D(_MainTex, uv) * _Color;
                clip(c.a - _Cutoff);
                c.rgb *= lerp(0.45, 1, saturate(1 - below * 1.5));
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
}
