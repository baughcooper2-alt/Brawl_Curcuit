// The thin lightning on a fighter with a full Surge Meter (SkinCurrent.cs): a ribbon with a white-hot middle, a line of colour, a
// dark edge that keeps it readable on a bright body, and a soft glow outside. uv.x: 0 the ribbon's side .. 1 its middle.
// Vertex colour: the line's colour, and how strong it is.
Shader "BrawlCircuit/SkinBolt"
{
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
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            // past `at`, over one pixel
            float cut (float v, float at) { float w = max(fwidth(v), 1e-4); return saturate((v - at) / w + 0.5); }

            fixed4 frag (v2f i) : SV_Target
            {
                float d = i.uv.x, k = i.color.a;
                float glow = d * d * d * 0.7 * k;
                float4 o = float4(i.color.rgb * glow, glow * 0.45); // (mostly added light)
                o = lerp(o, float4(0.03, 0.03, 0.2, 1), cut(d, 0.70) * 0.6 * saturate(k * 1.6));
                o = lerp(o, float4(i.color.rgb, 1), cut(d, 0.79) * saturate(k * 2));
                return lerp(o, 1, cut(d, 0.88) * saturate(k * 2));
            }
            ENDCG
        }
    }
}
