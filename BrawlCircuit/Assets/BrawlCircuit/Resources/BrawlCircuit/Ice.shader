// Toon ice (Frozone's ice path and crystals, ice shards and shots): see-through, its far faces drawn first in deep
// blue so the crystal has depth, its near faces shaded in three bands by facet off a fixed key light, a white rim where
// they turn away, a hard white glint where a facet catches the light, and a shine sweeping slowly across the ice.
// Vertex colour x _Color: tint and alpha (a melting piece fades by its vertices).
Shader "BrawlCircuit/Ice"
{
    Properties
    {
        _Color ("Color", Color) = (0.8,0.94,1,0.85)
        _Deep ("Deep Colour", Color) = (0.22,0.5,0.86,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        CGINCLUDE
        #include "UnityCG.cginc"
        fixed4 _Color, _Deep;
        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
        struct v2f { float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 wp : TEXCOORD1; fixed4 color : COLOR; };
        v2f vert (appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.wn = UnityObjectToWorldNormal(v.normal);
            o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.color = v.color * _Color;
            return o;
        }
        // the key light: up and to the left, in front (the camera looks along +Z)
        static const float3 Key = float3(-0.42, 0.74, -0.52);
        ENDCG

        // The far side, seen through the ice.
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = -normalize(i.wn);
                float lit = saturate(dot(n, normalize(Key))) * 0.5 + 0.5;
                return fixed4(_Deep.rgb * lit * i.color.rgb, i.color.a * 0.55);
            }
            ENDCG
        }

        // The near side.
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 l = normalize(Key);
                float facet = floor(saturate(dot(n, l)) * 3 + 0.5) / 3;                 // three toon bands
                float3 c = lerp(_Deep.rgb, i.color.rgb, 0.3 + 0.7 * facet);
                float rim = pow(1 - saturate(dot(n, v)), 2.5);
                float glint = step(0.93, saturate(dot(n, normalize(l + v))));            // a hard white highlight
                float sweep = frac((i.wp.x * 0.7 + i.wp.y) * 0.006 - _Time.y * 0.35);
                sweep = pow(saturate(1 - abs(sweep - 0.5) * 9), 2);                      // a band of shine moving across
                c += rim * 0.55 + glint * 0.8 + sweep * 0.3;
                float a = i.color.a * saturate(0.62 + 0.35 * rim + glint + sweep * 0.3);
                return fixed4(saturate(c), a);
            }
            ENDCG
        }
    }
}
