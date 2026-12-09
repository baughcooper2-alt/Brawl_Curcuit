// A living stage's 3D platform (LivingStage: Gaara's sand mesa, the Valley of the End's stone pillar): its painting,
// lightly shaded by the sun so its bulk reads (the painting has its own light and shade already), fighters' shadows
// on it, cut out where the painting is see-through. It can twist and rise as it's raised (the Hidden Leaf's intro):
// _Spin turns it about its middle, _Twist more toward its top, _Rise lifts it, _Form < 1 leaves its upper part still
// loose sand (eaten away with noise from the top down, a sandy rim on the edge). Its lowest stretch (down in the pit,
// under the water) darkens.
Shader "BrawlCircuit/StageArt"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _NoiseTex ("Noise", 2D) = "gray" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Float) = 0
        _Spin ("Spin (radians)", Float) = 0
        _Twist ("Twist toward the top (radians)", Float) = 0
        _Rise ("Rise (units)", Float) = 0
        _Form ("Formed (0..1)", Float) = 1
        _Span ("Height span (bottom y, top y)", Vector) = (-480, 0, 0, 0)
        _Rim ("Forming rim colour", Color) = (1, 0.85, 0.5, 1)
        _Shade ("Sun shading (0 flat .. 1 full)", Float) = 0.45
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    float _Spin, _Twist, _Rise, _Form, _Cutoff;
    float4 _Span;
    float Height01(float y) { return saturate((y - _Span.x) / max(_Span.y - _Span.x, 1)); }
    float3 Bend(float3 p, out float ang)
    {
        float h = Height01(p.y);
        ang = _Spin + _Twist * h * h;
        float s = sin(ang), c = cos(ang);
        float3 q = float3(p.x * c - p.z * s, p.y + _Rise, p.x * s + p.z * c);
        return q;
    }
    float3 Turn(float3 n, float ang)
    {
        float s = sin(ang), c = cos(ang);
        return float3(n.x * c - n.z * s, n.y, n.x * s + n.z * c);
    }
    ENDCG
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _NoiseTex;
            float4 _MainTex_ST;
            fixed4 _Color, _Rim;
            float _Shade;
            // cloud shadows drifting over everything (StageAtmosphere: _BC_Cloud x strength, y tile size, zw drift)
            sampler2D _BC_CloudTex;
            float4 _BC_Cloud;
            float CloudShade(float3 wp) { return _BC_Cloud.y > 0 ? 1 - _BC_Cloud.x * smoothstep(0.42, 0.72, tex2D(_BC_CloudTex, wp.xz / _BC_Cloud.y + _BC_Cloud.zw).r) : 1; }
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wn : TEXCOORD1; float h : TEXCOORD2; float3 op : TEXCOORD3; SHADOW_COORDS(4) };
            v2f vert (appdata_base v)
            {
                v2f o;
                float ang;
                float3 p = Bend(v.vertex.xyz, ang);
                o.h = Height01(v.vertex.y);
                o.op = v.vertex.xyz;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.wn = UnityObjectToWorldNormal(Turn(v.normal, ang));
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                TRANSFER_SHADOW(o);
                return o;
            }
            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv) * _Color;
                if (_Cutoff > 0) clip(t.a - _Cutoff);
                float n = tex2D(_NoiseTex, i.op.xy * 0.02 + i.op.zz * 0.013).r;
                float edge = _Form * 1.08 - i.h + (n - 0.5) * 0.16;
                clip(edge);
                float3 nn = normalize(i.wn) * (facing > 0 ? 1 : -1);
                float nl = saturate(dot(nn, normalize(_WorldSpaceLightPos0.xyz)));
                float atten = SHADOW_ATTENUATION(i) * CloudShade(mul(unity_ObjectToWorld, float4(i.op, 1)).xyz);
                float lit = lerp(1, lerp(0.66, 1.12, nl * atten), _Shade) * lerp(0.62, 1, atten);
                float3 c = t.rgb * lit;
                c *= lerp(0.35, 1, saturate((i.op.y - _Span.x) / max(1, (_Span.y - _Span.x) * 0.45))); // darker deep down
                c = lerp(c, _Rim.rgb, saturate(1 - edge / 0.04) * (_Form < 0.999 ? 1 : 0));
                return fixed4(c, 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            sampler2D _MainTex, _NoiseTex;
            float4 _MainTex_ST;
            struct v2f { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; float h : TEXCOORD2; float3 op : TEXCOORD3; };
            v2f vert (appdata_base v)
            {
                v2f o;
                float ang;
                o.h = Height01(v.vertex.y);
                o.op = v.vertex.xyz;
                v.vertex.xyz = Bend(v.vertex.xyz, ang);
                v.normal = Turn(v.normal, ang);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                if (_Cutoff > 0) clip(tex2D(_MainTex, i.uv).a - _Cutoff);
                float n = tex2D(_NoiseTex, i.op.xy * 0.02 + i.op.zz * 0.013).r;
                clip(_Form * 1.08 - i.h + (n - 0.5) * 0.16);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
