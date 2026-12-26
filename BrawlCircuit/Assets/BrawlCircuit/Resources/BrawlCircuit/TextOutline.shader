// The outline round a fighter's P1 / P2 tag (FighterView): copies of the text drawn in a ring round it in one flat colour.
// Each pixel is drawn once whatever overlaps (the stencil), so the outline is an even see-through band rather than
// darker where the copies cross; drawn before the text itself (a lower queue), which then lies over it.
Shader "BrawlCircuit/TextOutline"
{
    Properties
    {
        _MainTex ("Font Texture", 2D) = "white" {}
        _Color ("Color", Color) = (0,0,0,0.5)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always // (as the letters: a platform in front of the fighter would cut the band away and leave them bare)
        Cull Off
        Stencil { Ref 37 Comp NotEqual Pass Replace }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                clip(tex2D(_MainTex, i.uv).a - 0.5); // (the glyph's shape, crisp: a pixel is in or out)
                return _Color;
            }
            ENDCG
        }
    }
}
