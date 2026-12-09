// A plasma bubble (Rick's gravity ray holding someone): a see-through sphere of swirling energy. Bright bands of
// plasma crawl over it, a hot rim where it curves away, and the whole thing throbs (_Pulse 0..1, driven by the view).
Shader "BrawlCircuit/Plasma"
{
    Properties
    {
        _Color ("Color", Color) = (0.45,0.8,1,0.35)
        _Hot ("Hot colour", Color) = (0.85,1,1,1)
        _Pulse ("Pulse", Range(0,1)) = 0
        _Speed ("Swirl speed", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color, _Hot;
            float _Pulse, _Speed;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; float3 o : TEXCOORD2; };
            v2f vert (appdata_base i)
            {
                v2f o;
                // the surface wobbles a little as it throbs
                float t = _Time.y * _Speed;
                float wob = sin(i.vertex.y * 9 + t * 7) * sin(i.vertex.x * 8 - t * 5) * 0.025 * (0.5 + _Pulse);
                float4 p = i.vertex + float4(i.normal * wob, 0);
                o.pos = UnityObjectToClipPos(p);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(p);
                o.o = i.vertex.xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float rim = pow(1 - saturate(dot(n, normalize(i.v))), 2.0);
                float t = _Time.y * _Speed;
                float3 p = i.o * 6;
                // crawling bands of plasma: a few sine fields folded together, sharpened into thin bright veins
                float f = sin(p.x * 1.7 + t * 2.3 + sin(p.y * 2.1 - t * 1.7))
                        + sin(p.y * 1.9 - t * 2.9 + sin(p.z * 2.3 + t * 1.3))
                        + sin(p.z * 2.2 + t * 1.9 + sin(p.x * 1.6 - t * 2.1));
                float veins = pow(saturate(1 - abs(f) * 0.9), 6);
                float glow = 0.25 + 0.75 * _Pulse;
                float3 c = _Color.rgb * (0.6 + 0.6 * glow) + _Hot.rgb * (veins * (0.7 + 0.6 * _Pulse) + rim * 0.9);
                float a = saturate(_Color.a * (0.6 + 0.5 * glow) + veins * 0.7 + rim * 0.9);
                return fixed4(c, a);
            }
            ENDCG
        }
    }
}
