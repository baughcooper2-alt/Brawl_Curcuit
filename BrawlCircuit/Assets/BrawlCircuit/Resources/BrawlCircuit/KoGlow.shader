// The knockout's light (EffectsView.Ko3D.cs): the cone thrown out of the point a fighter left by, and the hoops that run
// back along it. Added on top of what's behind it, at its true depth (KoDepth.cginc). Vertex alpha: how bright; uv: along
// the cone, round it. _Streak: how much it breaks into rays; _Age: frames, for their drift.
Shader "BrawlCircuit/KoGlow"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) _Streak ("Streak", Float) = 0 _Age ("Age", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "KoDepth.cginc"
            float4 _Color;
            float _Streak, _Age;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata i) { v2f o; o.pos = KoPos(i.vertex.xyz); o.color = i.color * _Color; o.uv = i.uv; return o; }
            float hash (float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float ray (float a, float n) { float x = a * n, i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(hash(fmod(i, n) + n), hash(fmod(i + 1, n) + n), f); }
            fixed4 frag (v2f i) : SV_Target
            {
                float r = ray(frac(i.uv.y + _Age * 0.0012), 26) * 0.65 + ray(frac(i.uv.y - _Age * 0.002 + 1), 61) * 0.35;
                float k = lerp(1, saturate(r * r * 2.6), _Streak);
                return fixed4(i.color.rgb, saturate(i.color.a * k));
            }
            ENDCG
        }
    }
    FallBack Off
}
