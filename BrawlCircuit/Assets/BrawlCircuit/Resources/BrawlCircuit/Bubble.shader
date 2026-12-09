// Shield bubble (like Smash's): a see-through sphere in the player's colour with a
// bright rim where it curves away from the camera.
Shader "BrawlCircuit/Bubble"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,0.3)
        _RimPower ("Rim power", Float) = 2.2
        _Flash ("Flash", Range(0,1)) = 0
        // a hit's ripple: a bright ring spreading over the surface from where it struck (_RippleDir: from the bubble's
        // centre toward the contact, world space; _RipplePhase 0..1 how far it has spread; _Ripple its strength)
        _RippleDir ("Ripple dir", Vector) = (1,0,0,0)
        _RipplePhase ("Ripple phase", Range(0,1)) = 0
        _Ripple ("Ripple", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _RimPower, _Flash, _RipplePhase, _Ripple;
            float4 _RippleDir;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            v2f vert (appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(i.vertex);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float rim = pow(1 - saturate(dot(n, normalize(i.v))), _RimPower);
                // the ripple: a band at angle phase x 180 degrees from the contact, plus a hot spot where it struck
                float ang = acos(clamp(dot(n, normalize(_RippleDir.xyz)), -1, 1)) / 3.14159;
                float band = exp(-pow((ang - _RipplePhase * 0.9) / 0.07, 2)) * _Ripple;
                float spot = exp(-pow(ang / 0.12, 2)) * _Ripple * (1 - _RipplePhase);
                float3 c = lerp(_Color.rgb, 1, saturate(rim * 0.55 + _Flash * 0.6 + band + spot));
                float a = saturate(_Color.a * 0.55 + rim * 0.75 + _Flash * 0.35 + band * 0.8 + spot);
                return fixed4(c, a);
            }
            ENDCG
        }
    }
}
