// A copy of Kurenai (FighterView.Kurenai.cs): her own body, frozen in a pose, see-through and lit red at its edges. It comes apart from
// the ground up as it goes (_Gone 0..1), burning red along the line. The first pass only fills in the depth, so none of her inside or far
// side shows through her.
Shader "BrawlCircuit/FoxCopy"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Rim ("Rim", Color) = (1,0.12,0.2,1)
        _Flat ("How flat its colour is", Range(0,1)) = 0
        _Gone ("Gone", Range(0,1)) = 0
        _Low ("World height of its feet", Float) = 0
        _Tall ("How tall it is", Float) = 20
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _Tint, _Rim;
    float _Flat, _Gone, _Low, _Tall;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; };
    v2f vert (appdata_base v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord.xy;
        o.n = UnityObjectToWorldNormal(v.normal);
        o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
        return o;
    }
    float Hash(float2 q) { return frac(sin(dot(q, float2(127.1, 311.7))) * 43758.5453); }
    float Noise(float2 q)
    {
        float2 i = floor(q), f = frac(q);
        f = f * f * (3 - 2 * f);
        return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
    }
    // above 0: still there; near 0: burning
    float Left(float3 w)
    {
        if (_Gone <= 0) return 1;
        float h = saturate((w.y - _Low) / _Tall);
        return h * 0.6 + Noise(w.xy * (9 / _Tall)) * 0.3 + Noise(w.xy * (24 / _Tall)) * 0.1 - _Gone * 1.05;
    }
    ENDCG
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target { clip(Left(i.w)); return 0; }
            ENDCG
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float left = Left(i.w);
                clip(left);
                float3 view = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n);
                float edge = pow(1 - saturate(abs(dot(n, view))), 2);
                float3 c = tex2D(_MainTex, i.uv).rgb * (0.62 + 0.38 * saturate(n.y * 0.6 + 0.5));
                c = lerp(c, _Tint.rgb, _Flat);
                c = lerp(c * lerp(1, _Tint.rgb, 0.35), _Rim.rgb * 1.3, edge * 0.9);
                float burn = _Gone > 0 ? 1 - smoothstep(0, 0.10, left) : 0;
                c = lerp(c, _Rim.rgb * 1.6 + 0.25, burn);
                return fixed4(c, saturate(_Tint.a * (1 + 0.4 * edge) + burn * 0.6 * _Tint.a));
            }
            ENDCG
        }
    }
}
