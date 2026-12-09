// A set's water (SceneryStage gives it to materials named "water...", "sea" and "lake": Loot Lake, Inkwell Carnival's sea,
// Sugar Rush's lake, Titans Tower's bay). Its texture stays as painted; on it: two drifting ripple layers (procedural
// normals), the sun's glints stepped the toon way, the sky's colour reflected at grazing angles (fresnel), a faint
// horizon shimmer, and the stage's own mist and haze (SceneryLit's). A lightning strike (SceneryLightning sets
// _BC_Lightning: x, z, radius, strength) lights the water around it and sends a bright ring out. The glints and the
// reflection follow the REFLECTIONS setting (_BC_Reflect). Opaque: it sorts with the set.
Shader "BrawlCircuit/Water"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Mist ("Mist colour", Color) = (0.94, 0.78, 0.6, 1)
        _MistY ("Mist (start y, full y)", Vector) = (-110, -330, 0, 0)
        _Haze ("Haze (z near, z far, most)", Vector) = (120, 1000, 0.4, 0)
        _Warm ("Sunset warmth", Color) = (1, 1, 1, 1)
        _Shade ("Sun shading", Float) = 0.5
        _Ripple ("Ripple size (world units)", Float) = 14
        _Speed ("Ripple speed", Float) = 1
        _Glint ("Glint strength", Float) = 0.7
        _Reflect ("Sky reflection", Float) = 0.5
        _Toon ("Cartoon", Float) = 0
        _Cutoff ("Alpha cutoff", Float) = 0
        _Sway ("Sway", Float) = 0
        _SwayY ("Sway", Vector) = (0, 100, 0, 0)
        _SwayUV ("Sway UV", Float) = 0
        _Wind ("Wind", Float) = 0.6
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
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
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color, _Mist, _Warm;
            float4 _MistY, _Haze, _BC_Lightning;
            float _Shade, _Ripple, _Speed, _Glint, _Reflect, _Toon, _BC_Reflect;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wn : TEXCOORD1; float3 wp : TEXCOORD2; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1));
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }
            // two layers of rolling ripples: a small slope (x, z) at this point
            float2 Ripple(float2 p, float t)
            {
                float s = 6.2831853 / max(_Ripple, 0.5);
                float2 d1 = float2(0.8, 0.6), d2 = float2(-0.5, 0.86), d3 = float2(0.3, -0.95);
                float a = dot(p, d1) * s + t * 1.3, b = dot(p, d2) * s * 1.7 + t * 2.1, c = dot(p, d3) * s * 2.9 - t * 1.7;
                return d1 * cos(a) * 1.0 + d2 * cos(b) * 0.55 + d3 * cos(c) * 0.3;
            }
            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                fixed4 t4 = tex2D(_MainTex, i.uv);
                fixed3 t = t4.rgb * _Color.rgb;
                float3 n0 = normalize(i.wn) * (facing > 0 ? 1 : -1);
                float tm = _Time.y * _Speed;
                float2 sl = Ripple(i.wp.xz, tm) * 0.09;
                // (the water lies flat: its slopes tip the up normal)
                float3 n = normalize(n0 + float3(sl.x, 0, sl.y));
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float nl = saturate(dot(n, L));
                float lit = lerp(1, lerp(0.75, 1.08, nl), _Shade);
                float3 c = t * lit * _Warm.rgb;
                float refl = _BC_Reflect;
                // the sky at grazing angles
                float fres = pow(1 - saturate(dot(n0, v)), 3);
                float3 sky = unity_AmbientSky.rgb * 1.3;
                c = lerp(c, lerp(c, sky, 0.75), fres * _Reflect * refl);
                // the sun's glints, stepped
                float3 h = normalize(L + v);
                float sp = pow(saturate(dot(n, h)), 90);
                float g = lerp(sp, smoothstep(0.35, 0.55, sp), 0.7);
                c += _LightColor0.rgb * g * _Glint * refl * (0.4 + 0.6 * fres);
                // a lightning strike: the water round it lit up, a ring running out
                if (_BC_Lightning.w > 0)
                {
                    float d = distance(i.wp.xz, _BC_Lightning.xy);
                    float r = _BC_Lightning.z;
                    float glow = saturate(1 - d / (r * 1.6));
                    float ring = 1 - smoothstep(0, r * 0.25, abs(d - r * (1.0 - _BC_Lightning.w)));
                    c += (glow * glow * 0.55 + ring * 0.6) * _BC_Lightning.w * float3(0.85, 0.8, 1.0);
                }
                float haze = saturate((i.wp.z - _Haze.x) / max(1, _Haze.y - _Haze.x)) * _Haze.z;
                float mist = pow(saturate((_MistY.x - i.wp.y) / max(1, _MistY.x - _MistY.y)), 1.2);
                c = lerp(c, _Mist.rgb, max(haze, mist));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
    Fallback "BrawlCircuit/SceneryLit"
}
