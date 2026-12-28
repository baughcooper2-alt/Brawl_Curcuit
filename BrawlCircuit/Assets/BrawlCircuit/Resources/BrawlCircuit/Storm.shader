// The sky of Scourge's Final Smash (KrakenScene.cs): a wall of storm cloud behind the stage, fading in over whatever is there.
// Two sheets of cloud roll past each other, darker underneath, with a cold light left along the horizon (_Horizon: uv height).
// _Flash (uv x, uv y, how wide, how bright) lights the cloud from inside.
Shader "BrawlCircuit/Storm"
{
    Properties
    {
        _Fade ("How far in", Float) = 0
        _T ("Time", Float) = 0
        _Horizon ("Horizon (uv)", Float) = 0.4
        _Flash ("Lightning (uv x, uv y, width, strength)", Vector) = (0.5, 0.7, 0.2, 0)
        _Dark ("Cloud, in shade", Color) = (0.035, 0.045, 0.075, 1)
        _Mid ("Cloud", Color) = (0.13, 0.16, 0.22, 1)
        _Low ("Light on the horizon", Color) = (0.30, 0.37, 0.42, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-200" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Fade, _T, _Horizon;
            float4 _Flash;
            fixed4 _Dark, _Mid, _Low;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float a = 0.5, s = 0;
                for (int k = 0; k < 5; k++) { s += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; }
                return s;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv * float2(9, 7);
                float turn = fbm(p * 0.6 + float2(_T * 0.05, 0));
                float far = fbm(p + float2(_T * 0.10, turn * 1.6));
                float near = fbm(p * 0.62 + float2(_T * 0.22, -turn * 2.2) + 9);
                float c = smoothstep(0.28, 0.78, far * 0.55 + near * 0.6);
                float lit = saturate(fbm(p + float2(_T * 0.10, turn * 1.6) + float2(0.10, 0.22)) - far + 0.5); // (its upper edges catch what light there is)
                float3 col = lerp(_Dark.rgb, _Mid.rgb, c * (0.55 + 0.9 * lit));
                float up = i.uv.y - _Horizon;
                col = lerp(col, _Low.rgb, 0.75 * exp(-max(up, 0) * 9) * (0.6 + 0.4 * c));
                float2 d = (i.uv - _Flash.xy) * float2(1.6, 1) / max(_Flash.z, 0.01);
                col += float3(0.70, 0.80, 1.0) * _Flash.w * (exp(-dot(d, d) * 2.2) * (0.25 + 1.1 * c) + 0.10 * c);
                return fixed4(col, saturate(_Fade * 1.6 - (1 - c) * 0.6 * (1 - _Fade)));
            }
            ENDCG
        }
    }
}
