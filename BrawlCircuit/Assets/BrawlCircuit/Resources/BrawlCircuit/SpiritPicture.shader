// A picture made of light, in a Circuit Breaker's cutscene (BreakerScene.cs, "spirit": Kurenai's fox, her tails, her cuts): black is nothing, and
// it wavers like a flame, more toward its top. _Cover 1: a plain sheet of its colour laid over what's behind it instead (the light going out).
Shader "BrawlCircuit/SpiritPicture"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cover ("Covers what's behind", Float) = 0
        _T ("Seconds", Float) = 0
        _Waver ("How much it wavers", Float) = 0.006
    }
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Color;
            float _Cover, _T, _Waver;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float4 frag (v2f i) : SV_Target
            {
                if (_Cover > 0.5) return float4(_Color.rgb * _Color.a, _Color.a);
                float2 uv = i.uv;
                float up = uv.y * uv.y;
                uv.x += _Waver * up * (sin(uv.y * 14 - _T * 7) + 0.6 * sin(uv.y * 31 - _T * 11 + uv.x * 9));
                uv.y += _Waver * 0.7 * sin(uv.x * 17 + _T * 6) * up;
                float3 c = tex2D(_MainTex, uv).rgb * _Color.rgb * _Color.a;
                return float4(c * 1.25, dot(c, 0.2));
            }
            ENDCG
        }
    }
}
