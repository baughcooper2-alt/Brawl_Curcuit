// The 3D KO bursts (KoBurst3D): solid shapes in cel light with a dark outline, drawn over the whole scene but hiding one
// another properly: their depth is squeezed into the half of the depth range nearest the camera.
// COLOR.a: how much a face glows (0 lit .. 1 its own colour, a little over full). TEXCOORD0: the way out, for the outline.
Shader "BrawlCircuit/KoSolid"
{
    Properties { _Outline ("Outline width", Float) = 0.011 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite On
        ZTest LEqual
        CGINCLUDE
        #include "UnityCG.cginc"
        float _Outline;
        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float3 hull : TEXCOORD0; };
        struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
        float4 Near(float4 p)
        {
            #if defined(UNITY_REVERSED_Z)
            p.z = p.z * 0.5 + p.w * 0.5;
            #else
            p.z = p.z * 0.5 - p.w * 0.5;
            #endif
            return p;
        }
        ENDCG
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            v2f vert (appdata i)
            {
                v2f o;
                o.pos = Near(UnityObjectToClipPos(float4(i.vertex.xyz + i.hull * _Outline, 1)));
                o.color = i.color; o.n = 0; o.v = 0;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return fixed4(i.color.rgb * 0.22, 1); }
            ENDCG
        }
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            v2f vert (appdata i)
            {
                v2f o;
                o.pos = Near(UnityObjectToClipPos(i.vertex));
                o.color = i.color;
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(i.vertex);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float l = dot(n, normalize(float3(-0.35, 0.75, -0.56)));
                float lit = l > 0.35 ? 1.08 : l > -0.15 ? 0.86 : 0.62;
                float g = i.color.a;
                float rim = pow(1 - saturate(dot(n, normalize(i.v))), 3) * 0.25 * (1 - g);
                return fixed4(i.color.rgb * lerp(lit, 1.12, g) + rim, 1);
            }
            ENDCG
        }
    }
    FallBack Off
}
