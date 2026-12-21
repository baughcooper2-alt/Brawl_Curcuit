// A fighter's soft contact shadow: a dark radial disc laid on the floor under them (View/ContactShadows.cs), drawn over
// the deck without writing depth, pulled a little toward the camera so it never fights the floor.
Shader "BrawlCircuit/ContactShadow"
{
    Properties
    {
        _MainTex ("Falloff", 2D) = "white" {}
        _Color ("Color", Color) = (0.02,0.03,0.08,0.6)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            fixed4 frag(v2f i) : SV_Target { return fixed4(_Color.rgb, _Color.a * tex2D(_MainTex, i.uv).a); }
            ENDCG
        }
    }
}
