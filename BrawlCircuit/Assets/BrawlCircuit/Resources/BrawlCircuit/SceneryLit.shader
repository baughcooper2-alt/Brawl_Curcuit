// A scenery stage's 3D set (SceneryStage: the Jade Palace's platform, stairs, palace and summit): its texture lightly
// shaded by the sun (fighters' shadows on it), warmed by the sunset, hazing toward the mist with distance (_Haze: z near,
// z far, most) and sinking into the mist below a height (_MistY: where it starts, where it's all mist). _Toon 1: cartoon
// shading (the Evil Inc. stage's), a lit side and a shaded side instead of a smooth falloff. _Sway > 0: bends in the
// wind (the peach tree's branches and blossom, from _SwayY.x up to full at _SwayY.y; grass tufts by their own height,
// _SwayUV), harder in the gusts (_Wind); the trunk and the ground stay put. _Cutoff > 0: cut out (grass tufts). _Cull Front:
// an outline shell (a "hull_" part: a copy of a shape a little bigger, only its far side drawn: a black line round it, the
// drawn cartoon look of Brown Town).
// Optional scenery material detail (stage JSON materialDetail, 0 by default): glTF UV0 normal, metallic/roughness,
// separate occlusion and emissive textures. The original shading is retained at 0. This is a stylized material
// response in the current Built-in/Gamma renderer, not a new render pipeline or an HDR/IBL implementation.
// A stage with a look profile (StageLook; global _BC_Look 1) is lit properly instead: the sun's colour x n.l x its shadow,
// the trilight ambient, the profile's fill (_BC_FillLight / _BC_FillDir), the shade leaning toward its shadow colour
// (_BC_ShadowTint), a sheen on up-facing surfaces (_BC_LookSet.y), and its air: haze by depth behind the fighters
// (_BC_LookFog), height fog (_BC_LookHeight) and a band of glow at a height (_BC_LookGlow / _BC_LookGlowBand). The
// material detail above (normal map, occlusion, highlight, emission) applies on top of either path. _Glow 1 (a "glow_"
// part) stays self-lit. _BC_Look 0 (every other stage, the menus) keeps the formula above exactly.
Shader "BrawlCircuit/SceneryLit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BumpMap ("Normal map (glTF RGB)", 2D) = "bump" {}
        _OrmMap ("Metallic / roughness map (glTF GB)", 2D) = "white" {}
        _SceneryAoMap ("Occlusion map (glTF R)", 2D) = "white" {}
        _SceneryEmissionMap ("Emissive map", 2D) = "white" {}
        _SceneryNormalStrength ("Normal scale (0 off)", Float) = 0
        _SceneryHasMR ("Use metal/rough texture", Float) = 0
        _SceneryRoughness ("Roughness factor", Range(0,1)) = 0.8
        _SceneryMetallic ("Metallic factor", Range(0,1)) = 0
        _SceneryAoStrength ("Occlusion strength", Range(0,1)) = 0
        _SceneryEmissionColor ("Emission factor", Color) = (0,0,0,1)
        _Quiet ("Fine detail taken off its top (a floor under a fight)", Range(0,1)) = 0
        _SceneryMaterialDetail ("Remastered material detail", Range(0,1)) = 0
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
        _Glow ("Self-lit (a glow_ part, under a look profile)", Float) = 0
        _Alpha ("Opacity (a glass_ part: SceneryStage makes it blended)", Range(0,1)) = 1
        _Crowd ("Light kept (the crowd, under a look profile)", Range(0,1)) = 1
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull [_Cull]
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex;
            sampler2D _BumpMap, _OrmMap, _SceneryAoMap, _SceneryEmissionMap;
            float _SceneryNormalStrength, _SceneryHasMR, _SceneryRoughness, _SceneryMetallic;
            float _SceneryAoStrength, _SceneryMaterialDetail, _BC_Reflect;
            float4 _SceneryEmissionColor;
            float4 _MainTex_ST;
            fixed4 _Color, _Mist, _Warm;
            float4 _MistY, _Haze;
            float _Shade, _Toon, _Cutoff, _Sway, _SwayUV, _Wind, _Glow, _Alpha;
            // a stage's look profile (StageLighting)
            float _BC_Look;
            float4 _BC_FillLight, _BC_FillDir, _BC_ShadowTint, _BC_LookSet, _BC_LookFog, _BC_LookFogColor, _BC_LookHeight, _BC_LookGlow, _BC_LookGlowBand;
            // the background, quieter than the fighters (z near, z far, colour kept, contrast kept; the tone its contrast
            // closes in on, a light kept; x: texture detail softened, mip levels), the crowd dimmer still (_Crowd)
            float4 _BC_LookBack, _BC_LookBackTone, _BC_LookBackSoft;
            float _BC_Smooth, _Crowd, _Quiet;
            float4 _SwayY;
            // a stage's moving spotlights (StageSpots): diffuse light by the surface's facing (toon: stepped; wrap: half-lambert), and through
            // rimOut a rim on the edges turned toward them
            float4 _BC_SpotPos[6], _BC_SpotDir[6], _BC_SpotCol[6];
            float _BC_SpotN;
            float3 StageSpots(float3 wp, float3 n, float3 v, float toon, float wrap, out float3 rimOut)
            {
                float3 d = 0;
                rimOut = 0;
                int lamps = (int)_BC_SpotN;
                [loop] for (int s = 0; s < lamps; s++)
                {
                    float3 L = _BC_SpotPos[s].xyz - wp;
                    float far = dot(L, L), along = dot(-L, _BC_SpotDir[s].xyz), edge = _BC_SpotDir[s].w;
                    // (outside its cone: most of the screen, so told apart before anything dear is worked out; the cones are narrow, edge > 0)
                    [branch] if (along > 0 && along * along > edge * edge * far && far <= _BC_SpotPos[s].w * _BC_SpotPos[s].w)
                    {
                    float dist = sqrt(far);
                    L /= max(dist, 1e-3);
                    float cosA = along / max(dist, 1e-3);
                    float cone = smoothstep(_BC_SpotDir[s].w, _BC_SpotCol[s].w, cosA);
                    float nl = saturate(dot(n, L) * (1 - 0.5 * wrap) + 0.5 * wrap); // (wrap: a lamp low over the floor still lights it)
                    nl = lerp(nl, smoothstep(0.12, 0.28, nl), toon);
                    d += _BC_SpotCol[s].rgb * cone * nl;
                    rimOut += _BC_SpotCol[s].rgb * cone * pow(1 - saturate(dot(n, v)), 2.5) * saturate(dot(n, L) * 0.6 + 0.4);
                    }
                }
                return d;
            }
            // cloud shadows drifting over everything (StageAtmosphere: _BC_Cloud x strength, y tile size, zw drift)
            sampler2D _BC_CloudTex;
            float4 _BC_Cloud;
            float CloudShade(float3 wp) { return _BC_Cloud.y > 0 ? 1 - _BC_Cloud.x * smoothstep(0.42, 0.72, tex2D(_BC_CloudTex, wp.xz / _BC_Cloud.y + _BC_Cloud.zw).r) : 1; }
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wn : TEXCOORD1; float3 wp : TEXCOORD2; SHADOW_COORDS(3) float4 wt : TEXCOORD4; };
            v2f vert (appdata_full v)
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
                // Keep the handedness of the GLB tangent through non-uniform/mirrored transforms.
                o.wt = float4(mul((float3x3)unity_ObjectToWorld, v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                TRANSFER_SHADOW(o);
                return o;
            }
            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                float back = _BC_Look > 0.5 && _BC_LookBack.y > 0 ? smoothstep(_BC_LookBack.x, _BC_LookBack.y, i.wp.z) : 0;
                fixed4 t4 = tex2Dbias(_MainTex, float4(i.uv, 0, back * _BC_LookBackSoft.x));
                if (_Cutoff > 0) clip(t4.a - _Cutoff);
                fixed3 t = t4.rgb * _Color.rgb;
                // a floor the fight is on: its planks, scratches and painted badge closer to the colour round them
                if (_Quiet > 0) t = lerp(t, lerp(tex2Dbias(_MainTex, float4(i.uv, 0, 3.5)).rgb, tex2Dbias(_MainTex, float4(i.uv, 0, 6)).rgb, 0.55) * _Color.rgb, _Quiet * smoothstep(0.6, 0.9, normalize(i.wn).y));
                float face = facing > 0 ? 1 : -1;
                float detail = saturate(_SceneryMaterialDetail);
                float3 n = normalize(i.wn) * face;
                // The loader supplies authored or rebuilt tangents. If a mesh has no usable tangent, use its
                // geometry normal rather than introducing a bogus normal-map direction.
                if (detail > 0 && _SceneryNormalStrength > 0)
                {
                    float3 tangent = i.wt.xyz - n * dot(n, i.wt.xyz);
                    if (dot(tangent, tangent) > 1e-8 && abs(i.wt.w) > 0.5)
                    {
                        tangent = normalize(tangent);
                        float3 bitangent = cross(n, tangent) * i.wt.w;
                        float3 mapped = tex2D(_BumpMap, i.uv).rgb * 2 - 1;
                        mapped.xy *= _SceneryNormalStrength * detail;
                        n = normalize(tangent * mapped.x + bitangent * mapped.y + n * max(mapped.z, 0.05));
                    }
                }
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float nl = saturate(dot(n, lightDir));
                float atten = SHADOW_ATTENUATION(i) * CloudShade(i.wp);
                float k = nl * atten;
                k = lerp(k, smoothstep(0.28, 0.36, k) * 0.75 + 0.25 * k, _Toon); // cartoon: a lit side and a shaded side
                bool looked = _BC_Look > 0.5;
                float3 c;
                float shadeAmt = _Shade; // (how much the light shapes it: the material detail's highlight follows it)
                if (looked)
                {
                    // a look profile: the sun's colour, the ambient, the fill; the shade leaning toward the shadow colour
                    float3 amb = ShadeSH9(float4(n, 1));
                    float3 fill = _BC_FillLight.rgb * saturate(dot(n, _BC_FillDir.xyz) * 0.6 + 0.4); // (wrapped: the far side too, softly)
                    float3 shadeMul = lerp(float3(1, 1, 1), _BC_ShadowTint.rgb, _BC_ShadowTint.a * (1 - k));
                    float3 light = _LightColor0.rgb * k + (amb + fill) * shadeMul;
                    // the lights added up as light, not as screen brightness: an even fall from lit to shaded, no burnt tops
                    if (_BC_Smooth > 0) light = pow(max(pow(_LightColor0.rgb, 2.2) * k + pow(max((amb + fill) * shadeMul, 0), 2.2), 1e-5), 1 / 2.2);
                    shadeAmt = _Glow > 0.5 ? 0.12 : (_BC_LookSet.x >= 0 ? _BC_LookSet.x : _Shade);
                    c = lerp(t * _Warm.rgb, t * light, shadeAmt);
                    float3 spotRim; // (a pool of spotlight on the deck and the field; not on self-lit parts)
                    c += t * StageSpots(i.wp, n, normalize(_WorldSpaceCameraPos - i.wp), _Toon, 1, spotRim) * (1 - _Glow) * saturate(shadeAmt + 0.3);
                }
                else
                {
                    float lit = lerp(1, lerp(0.62, 1.12, k), _Shade) * lerp(0.7, 1, atten);
                    c = t * lit * _Warm.rgb;
                }
                if (detail > 0)
                {
                    // glTF packs perceptual roughness in G and metalness in B. Occlusion is a separate R map;
                    // do not assume the red channel of every metallic/roughness texture contains occlusion.
                    float rough = _SceneryRoughness;
                    float metal = _SceneryMetallic;
                    float packedAo = 1;
                    if (_SceneryHasMR > 0)
                    {
                        float3 orm = tex2D(_OrmMap, i.uv).rgb;
                        rough *= orm.g;
                        metal *= orm.b;
                        packedAo = orm.r;
                    }
                    rough = clamp(rough, 0.08, 1);
                    metal = saturate(metal);
                    float ao = 1;
                    if (_SceneryHasMR > 1.5) // (the same picture holds the occlusion, as most sets have it: read once)
                        ao = lerp(1, packedAo, _SceneryAoStrength);
                    else if (_SceneryAoStrength > 0)
                        ao = lerp(1, tex2D(_SceneryAoMap, i.uv).r, _SceneryAoStrength);
                    // Retain texture-painted light and the original shade/toon controls. Add a controlled,
                    // roughness-dependent highlight and colored grazing sheen, not a second full diffuse light.
                    float3 v = normalize(_WorldSpaceCameraPos.xyz - i.wp);
                    float3 halfDir = normalize(lightDir + v + float3(0, 0, 1e-5));
                    float gloss = 1 - rough;
                    float spec = pow(saturate(dot(n, halfDir)), lerp(6, 128, gloss * gloss));
                    float fresnel = pow(1 - saturate(dot(n, v)), 4);
                    float3 f0 = lerp(float3(0.04, 0.04, 0.04), saturate(t), metal);
                    float3 lightTint = _LightColor0.rgb / max(1, max(_LightColor0.r, max(_LightColor0.g, _LightColor0.b)));
                    c *= lerp(1, ao, detail * 0.45);
                    c += detail * saturate(_BC_Reflect) * saturate(shadeAmt) * lightTint * f0 *
                         (spec * nl * atten * lerp(0.15, 1.1, gloss) + fresnel * gloss * (0.06 + metal * 0.24));
                    if (max(_SceneryEmissionColor.r, max(_SceneryEmissionColor.g, _SceneryEmissionColor.b)) > 0)
                        c += detail * tex2D(_SceneryEmissionMap, i.uv).rgb * _SceneryEmissionColor.rgb;
                }
                if (looked)
                {
                    // a sheen on up-facing surfaces (a polished deck): the air's colour at grazing angles, the sun's highlight
                    float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                    float up = saturate(n.y);
                    float fres = pow(1 - saturate(dot(n, v)), 4);
                    float spec = pow(saturate(dot(n, normalize(lightDir + v))), 60) * atten;
                    c += (_BC_LookFogColor.rgb * fres * 0.6 + _LightColor0.rgb * spec * 0.5) * _BC_LookSet.y * up * (1 - _Glow);
                    // the air: haze by depth behind the fighters, height fog below the set, a glow band at a height
                    if (back > 0)
                    {
                        float w = back * (1 - 0.55 * _Glow); // (lamps and screens keep more of theirs)
                        float bl = dot(c, float3(0.299, 0.587, 0.114));
                        float3 b = lerp(bl.xxx, c, _BC_LookBack.z);
                        b = lerp(_BC_LookBackTone.rgb, b, _BC_LookBack.w) * _BC_LookBackTone.a;
                        c = lerp(c, b, w) * lerp(1, _Crowd, back);
                    }
                    float hz = saturate((i.wp.z - _BC_LookFog.x) / (_BC_LookFog.y - _BC_LookFog.x));
                    hz = hz * (2 - hz) * _BC_LookFog.z;
                    float hf = saturate((_BC_LookHeight.x - i.wp.y) / (_BC_LookHeight.x - _BC_LookHeight.y));
                    hf = hf * hf * (3 - 2 * hf) * _BC_LookHeight.z;
                    c = lerp(c, _BC_LookFogColor.rgb, max(hz, hf));
                    float gb = (i.wp.y - _BC_LookGlowBand.x) / _BC_LookGlowBand.y;
                    c += _BC_LookGlow.rgb * _BC_LookGlow.a * exp(-gb * gb) * saturate(i.wp.z / max(1, _BC_LookFog.x)); // (only behind the fighters)
                    return fixed4(c, _Alpha);
                }
                float haze = saturate((i.wp.z - _Haze.x) / max(1, _Haze.y - _Haze.x)) * _Haze.z;
                float mist = pow(saturate((_MistY.x - i.wp.y) / max(1, _MistY.x - _MistY.y)), 1.2);
                c = lerp(c, _Mist.rgb, max(haze, mist));
                return fixed4(c, _Alpha);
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
