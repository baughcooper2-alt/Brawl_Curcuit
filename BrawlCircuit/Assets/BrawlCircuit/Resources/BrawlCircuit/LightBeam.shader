// A stage spotlight's visible beam (StageSpots / SceneryStage "spots"): an open cone from the lamp (uv.y 0) to where it
// lands (uv.y 1), added over the scene. Brightest through its middle (where the cone faces the eye), soft at its
// silhouette, fading along its length and right at the lamp, and gone close to the camera.
Shader "BrawlCircuit/LightBeam"
{
    Properties
    {
        _Color ("Colour (a: strength)", Color) = (1, 1, 1, 0.1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; float along : TEXCOORD0; float3 wn : TEXCOORD1; float3 wp : TEXCOORD2; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.pos = UnityWorldToClipPos(o.wp);
                o.along = v.texcoord.y;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                // through its middle: the normal against the view across the beam (seen end-on too, not only side-on)
                float3 axis = normalize(float3(unity_ObjectToWorld._m02, unity_ObjectToWorld._m12, unity_ObjectToWorld._m22));
                float3 across = v - axis * dot(v, axis);
                float core = pow(abs(dot(normalize(i.wn), across / max(length(across), 1e-3))), 1.6);
                core *= 1 + 1.5 * abs(dot(v, axis)); // (looking down its length: more of it in the way)
                float fade = pow(saturate(1 - i.along), 0.7) * smoothstep(0.0, 0.03, i.along);
                float nearCam = saturate(distance(_WorldSpaceCameraPos, i.wp) / 180 - 0.3);
                return fixed4(_Color.rgb * (_Color.a * core * fade * nearCam), 1);
            }
            ENDCG
        }
    }
}
