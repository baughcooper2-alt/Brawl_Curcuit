// The charge in Kurenai's sword, showing in her tails (FighterView.Tails.cs): red fire laid over each lit tail, running out to its tip.
// _Lit: how lit each of the nine is (the last two are spirits: nothing under them but the fire itself).
// TEXCOORD1: which tail, how far along it (0 root..1 tip), and 1 for a spirit.
Shader "BrawlCircuit/FoxTail"
{
    Properties
    {
        _Red ("Fire", Color) = (0.86,0.02,0.07,1)
        _Pale ("Hottest", Color) = (1,0.80,0.62,1)
        _Beat ("Beat", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Red, _Pale;
            float _Beat, _Lit[9];
            struct app { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float3 tail : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float4 t : TEXCOORD2; };
            v2f vert (app v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.t = float4(v.tail.y, v.tail.z, _Lit[(int)(v.tail.x + 0.5)], v.tail.x);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float along = saturate(i.t.x), spirit = i.t.y, lit = saturate(i.t.z);
                clip(lit - 0.004);
                float3 view = normalize(_WorldSpaceCameraPos - i.w);
                float edge = pow(1 - saturate(abs(dot(normalize(i.n), view))), 1.6);
                // it catches at the root and climbs to the tip
                float reach = smoothstep(along - 0.22, along + 0.02, lit * 1.24 - 0.0);
                // deep red over the fur, tongues of it running up, and the hottest of it only at the edges and the very tip
                float run = pow(0.5 + 0.5 * sin(along * 15 - _Time.y * 8 + i.t.w * 2.1 + i.w.y * 0.6), 3);
                float hot = saturate(edge * (0.55 + 0.45 * along) + smoothstep(0.86, 1.0, along) * 0.8 + run * along * 0.30);
                float3 c = lerp(_Red.rgb, _Pale.rgb, hot * hot) * (0.95 + 0.75 * hot + 0.25 * _Beat);
                float a = lerp(smoothstep(0.02, 0.55, along) * 0.88 + 0.12 * edge, 0.24 + 0.80 * edge + 0.08 * run + 0.25 * smoothstep(0.7, 1.0, along), spirit) * reach;
                a *= lerp(1, smoothstep(0.0, 0.22, along), spirit); // (a spirit's comes out of nothing)
                return fixed4(c * a, saturate(a * lerp(1, 0.38, spirit)));
            }
            ENDCG
        }
    }
}
