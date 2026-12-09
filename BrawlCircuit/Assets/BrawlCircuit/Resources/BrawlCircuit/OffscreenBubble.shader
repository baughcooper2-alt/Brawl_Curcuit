// The off-screen bubble (like Smash's magnifier): a live picture of a fighter who's left the view,
// cut to a circle with a ring in their player colour. Drawn by the HUD with Graphics.DrawTexture.
Shader "BrawlCircuit/OffscreenBubble"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        _Ring ("Ring colour", Color) = (1,1,1,1)
        _RingWidth ("Ring width (of the radius)", Float) = 0.14
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Ring;
            float _RingWidth;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = i.texcoord.xy;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2;           // 0 at the centre, 1 at the edge
                float aa = fwidth(d) * 1.5;
                float inside = 1 - smoothstep(1 - _RingWidth - aa, 1 - _RingWidth, d);
                float disc = 1 - smoothstep(1 - aa, 1, d);
                fixed4 pic = tex2D(_MainTex, i.uv);
                fixed4 c = lerp(_Ring, fixed4(pic.rgb, 1), inside);
                c.a = disc;
                return c;
            }
            ENDCG
        }
    }
}
