// A scenery stage's 3D set (SceneryStage: the Jade Palace's platform, stairs, palace and summit): its texture lightly
// shaded by the sun (fighters' shadows on it), warmed by the sunset, hazing toward the mist with distance (_Haze: z near,
// z far, most) and sinking into the mist below a height (_MistY: where it starts, where it's all mist). _Toon 1: cartoon
// shading (the Evil Inc. stage's), a lit side and a shaded side instead of a smooth falloff. _Sway > 0: bends in the
// wind (the peach tree's branches and blossom, from _SwayY.x up to full at _SwayY.y; grass tufts by their own height,
// _SwayUV), harder in the gusts (_Wind); the trunk and the ground stay put. _Cutoff > 0: cut out (grass tufts). _Cull Front:
// an outline shell (a "hull_" part: a copy of a shape a little bigger, only its far side drawn: a black line round it, the
// drawn cartoon look of Brown Town).
Shader "BrawlCircuit/SceneryLit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Mist ("Mist colour", Color) = (0.94, 0.78, 0.6, 1)
        _MistY ("Mist (start y, full y)", Vector) = (-110, -330, 0, 0)
        _Haze ("Haze (z near, z far, most)", Vector) = (120, 1000, 0.4, 0)
        _Warm ("Sunset warmth", Color) = (1.06, 0.97, 0.88, 1)
        _Shade ("Sun shading (0 flat .. 1 full)", Float) = 0.8
        _Toon ("Cartoon (two flat tones) 0..1", Float) = 0
        _Cutoff ("Alpha cutoff (grass tufts)", Float) = 0
        _Sway ("Sway (units at the top)", Float) = 0
        _SwayY ("Sway (root y, top y)", Vector) = (0, 100, 0, 0)
        _SwayUV ("Sway by the card's height (uv.y) instead of y", Float) = 0
        _Wind ("Wind (gusts)", Float) = 0.6
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (Front: an inverted-hull outline)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color, _Mist, _Warm;
            float4 _MistY, _Haze;
            float _Shade, _Toon, _Cutoff, _Sway, _SwayUV, _Wind;
            float4 _SwayY;
            // cloud shadows drifting over everything (StageAtmosphere: _BC_Cloud x strength, y tile size, zw drift)
            sampler2D _BC_CloudTex;
            float4 _BC_Cloud;
            float CloudShade(float3 wp) { return _BC_Cloud.y > 0 ? 1 - _BC_Cloud.x * smoothstep(0.42, 0.72, tex2D(_BC_CloudTex, wp.xz / _BC_Cloud.y + _BC_Cloud.zw).r) : 1; }
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wn : TEXCOORD1; float3 wp : TEXCOORD2; SHADOW_COORDS(3) };
            v2f vert (appdata_base v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (_Sway > 0)
                {
                    float h = _SwayUV > 0 ? v.texcoord.y : saturate((wp.y - _SwayY.x) / max(1, _SwayY.y - _SwayY.x));
                    float t = _Time.y * (0.8 + 0.6 * _Wind);
                    float ph = wp.x * 0.013 + wp.z * 0.021;   // neighbouring parts a little out of step: a ripple through it
                    float wave = sin(t * 1.1 + ph) * 0.65 + sin(t * 2.7 + ph * 1.9) * 0.35;
                    float k = _Sway * h * h * (0.5 + _Wind);
                    wp.x += k * (0.35 + wave);
                    wp.z += k * 0.3 * sin(t * 1.7 + ph * 1.3);
                    wp.y -= k * 0.15 * (1 + wave);
                }
                o.wp = wp;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                TRANSFER_SHADOW(o);
                return o;
            }
            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                fixed4 t4 = tex2D(_MainTex, i.uv);
                if (_Cutoff > 0) clip(t4.a - _Cutoff);
                fixed3 t = t4.rgb * _Color.rgb;
                float3 n = normalize(i.wn) * (facing > 0 ? 1 : -1);
                float nl = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                float atten = SHADOW_ATTENUATION(i) * CloudShade(i.wp);
                float k = nl * atten;
                k = lerp(k, smoothstep(0.28, 0.36, k) * 0.75 + 0.25 * k, _Toon); // cartoon: a lit side and a shaded side
                float lit = lerp(1, lerp(0.62, 1.12, k), _Shade) * lerp(0.7, 1, atten);
                float3 c = t * lit * _Warm.rgb;
                float haze = saturate((i.wp.z - _Haze.x) / max(1, _Haze.y - _Haze.x)) * _Haze.z;
                float mist = pow(saturate((_MistY.x - i.wp.y) / max(1, _MistY.x - _MistY.y)), 1.2);
                c = lerp(c, _Mist.rgb, max(haze, mist));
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
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Cutoff;
            struct v2f { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; };
            v2f vert (appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.uv = v.texcoord.xy;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                if (_Cutoff > 0) clip(tex2D(_MainTex, i.uv).a - _Cutoff);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
