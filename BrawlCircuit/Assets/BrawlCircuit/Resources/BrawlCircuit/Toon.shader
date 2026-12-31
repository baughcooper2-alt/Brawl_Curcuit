// Brawl Circuit toon shader (Built-in Render Pipeline).
// Same look as the web build: saturated + posterized colours, 2-band lighting,
// signature-colour rim light, hue shift for alt costumes, screen-space
// inverted-hull outline, optional alpha cut-out (_Cutoff) for decals. Lives in
// Resources so Shader.Find works in builds.
// _TrueColour (the .glb models: fighters, their props, thrown things): the sun and sky
// together light about 1.7x, which burned whites and light colours out flat (no
// shading left on them); scaled so the sunlit side shows the model's own colours,
// highlights rolling off toward white instead of clipping.
// Looks (v2, models.json profile "look": FighterView.Stylize sets these; every default is the v1 look exactly):
// _ShadeSoft widens the lit / shaded step into a soft transition (cartoon, metal), _Band2 adds a darker second cel tone
// in the deepest shade (anime), _Spec / _Gloss a toon-stepped specular (plastic, lacquer, armour), _Metal a sheen of
// the sky and ground ambient at grazing angles (armour, chrome), _OutlineMix tints the ink line toward the colour under
// it (anime's softer lines). The speculars and sheen follow the REFLECTIONS setting (global _BC_Reflect).
// Painted models (look "painted": the owner's detailed, textured fighters): _Sat 1 keeps their colours as painted (the
// v1 boost is 1.3), _BumpMap / _BumpAmt bring in their normal map, _OrmMap / _OrmAmt their glTF occlusion / roughness /
// metal map (shade in the creases; the speculars only where it's glossy, the sheen only where it's metal).
// _KeepColour (the fighters with the painted look, FighterView): the lights model them without washing out their paint. The
// sun, the ambient and the spotlights together stop a little over full brightness and lose most of their own tint, the
// highlights keep their hue instead of clipping toward white, and the rim lights are thin, softer and part of the paint's
// colour. 0 is the shader as it was.
// A stage's look profile (StageLook) adds its fill light (_BC_FillLight, _BC_FillDir) to the ambient and leans the shade
// toward its shadow colour (_BC_ShadowTint, a: how far); both 0 off.
// _GlowMap / _GlowAmt: a model's own light (its glTF emissive map: Scourge's anchor); _Paint: painted over in one colour, still
// lit (his camouflage). Both off unless set.
// _Dissolve (the entrances' set pieces: the Hollow Knight's bench, lamp and paving): broken up from the top down along a
// speckled, glowing edge (DissolveEdge); 0 leaves the shader as it was.
Shader "BrawlCircuit/Toon"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Rim ("Rim Colour", Color) = (0,0,0,1)
        _RimKeep ("How much rim light reaches it (0 inside a mouth)", Float) = 1
        _Tint ("Tint", Color) = (1,1,1,1)
        _TintAmt ("Tint Amount", Float) = 0
        _Hue ("Hue Shift (turns)", Float) = 0
        [NoScaleOffset] _Skin ("Palette table (what each of its colours becomes)", 3D) = "" {}
        _SkinOn ("Palette table on (0..1: how much of it)", Float) = 0
        [NoScaleOffset] _SkinTo ("Palette table it fades on to", 3D) = "" {}
        _SkinMix ("How far on to it (0..1)", Float) = 0
        _Dim ("Dim", Float) = 1
        _Posterize ("Posterize Levels", Float) = 7
        _Emission ("Emission", Color) = (0,0,0,0)
        _Outline ("Outline Width (screen)", Float) = 0.0035
        _OutlineColor ("Outline Colour", Color) = (0.02,0.03,0.05,1)
        _FurAmt ("Fur Sway (world units, 0 = off)", Float) = 0
        _FurVel ("Fur Velocity (world units/frame)", Vector) = (0,0,0,0)
        _FurUV ("Fur Stroke Ripple", Float) = 0
        _Cutoff ("Alpha Cutoff (0 = opaque)", Float) = 0
        _TrueColour ("Lit to show its own colours (models)", Float) = 0
        _Dissolve ("Dissolve (0 = whole, 1 = gone)", Float) = 0
        _DissolveBase ("Dissolve: bottom (world y)", Float) = 0
        _DissolveSpan ("Dissolve: height (world)", Float) = 100
        _DissolveGlow ("Dissolve: edge glow", Color) = (0.75,0.85,1,1)
        _ShadeSoft ("Shade transition width (0 = hard cel)", Float) = 0
        _Band2 ("Second shade tone (anime)", Float) = 0
        _Spec ("Specular strength", Float) = 0
        _Gloss ("Specular tightness", Float) = 32
        _SpecCol ("Specular colour", Color) = (1,1,1,1)
        _Metal ("Metal sheen", Float) = 0
        _OutlineMix ("Outline tinted toward the surface", Float) = 0
        _Sat ("Saturation boost", Float) = 1.3
        _BumpMap ("Normal map (glTF, OpenGL)", 2D) = "bump" {}
        _BumpAmt ("Normal map strength (0 = off)", Float) = 0
        _OrmMap ("Occlusion / roughness / metal (glTF)", 2D) = "white" {}
        _OrmAmt ("ORM map in use (0 = off)", Float) = 0
        _LampTint ("Glowing paint: colour over its own (white = its own)", Color) = (1,1,1,1)
        _LampAmt ("Glowing paint: brighter by", Float) = 0
        _KeepColour ("Lights keep the paint's colours (fighters)", Float) = 0
        _GlowMap ("Its own light (glTF emissive)", 2D) = "black" {}
        _GlowAmt ("Its own light: how bright", Float) = 1
        _Paint ("Painted over (a: how much)", Color) = (0,0,0,0)
        _Level ("Filled up to (world x, y, slope along x, how thick its top line is; 0: not a tank)", Vector) = (0,0,0,0)
        _Cull ("Cull (2 back, 0 off: the inside faces too, darkened)", Float) = 2
        _See ("See-through by its alpha (Mats.SeeThrough sets this and the three below)", Float) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        CGINCLUDE
        // Fur sway: the pelt trails behind the direction of travel and ripples
        // in waves. A pure function of world position + normal, so vertices
        // shared between materials (fur / chest / face) move together: no cracks.
        float _FurAmt;
        float4 _FurVel;
        float3 FurOffset(float3 wp, float3 wn)
        {
            if (_FurAmt <= 0) return 0;
            float t = _Time.y;
            float strand = sin(dot(wp, float3(1.7, 2.3, 1.3))) * 0.5 + 0.5;          // per-tuft variation
            float wave = sin(t * 6.0 + wp.y * 0.35 + wp.x * 0.2 + strand * 6.2831);
            float wave2 = sin(t * 11.0 - wp.y * 0.6 + strand * 12.0);
            float3 v = _FurVel.xyz;
            float speed = length(v);
            float3 dir = speed > 1e-4 ? v / speed : float3(0, 0, 0);
            float trail = saturate(-dot(wn, dir)) * 0.7 + 0.3;                        // back side flows most
            float3 drag = -dir * min(speed, 6.0) * 0.35 * trail * (0.4 + 0.6 * strand);
            float3 ripple = wn * (wave * 0.6 + wave2 * 0.25) * (0.35 + min(speed, 6.0) * 0.12);
            return (drag + ripple) * _FurAmt;
        }

        // Dissolve (the Hollow Knight's bench, its lamp and paving breaking up into motes, and forming out of them): a
        // speckled edge of 3D value noise sweeping down from the top, everything above it cut away, a glow along it.
        float _Dissolve, _DissolveBase, _DissolveSpan;
        float Hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Noise3(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }
        // how far past the edge this point is (< 0: dissolved away)
        float DissolveEdge(float3 wp)
        {
            float h = saturate((wp.y - _DissolveBase) / max(_DissolveSpan, 0.001));
            float n = Noise3(wp * 0.35) * 0.65 + Noise3(wp * 1.3) * 0.35;
            return n * 0.6 + (1.0 - h) * 0.4 - (_Dissolve * 1.1 - 0.05);
        }
        ENDCG

        Pass
        {
            Name "OUTLINE"
            Cull Front
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Outline, _Cutoff, _OutlineMix;
            fixed4 _OutlineColor, _Color;
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                wp += FurOffset(wp, UnityObjectToWorldNormal(v.normal));
                o.wp = wp;
                o.pos = UnityWorldToClipPos(wp);
                float3 n = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal);
                float2 d = mul((float2x2)UNITY_MATRIX_P, n.xy);
                float l = length(d);
                if (l > 1e-5) o.pos.xy += (d / l) * _Outline * o.pos.w;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                // a cut-out (a decal card, Terraria Guy's flat double-sided pixel pieces and items) with no outline asked for:
                // draw nothing. (This pass draws the back faces in the outline colour and never cuts out by alpha: on a flat
                // piece with a face each way it painted the whole near side black.)
                if (_Cutoff > 0) clip(_Outline - 1e-6);
                if (_Dissolve > 0) clip(DissolveEdge(i.wp));
                return lerp(_OutlineColor, fixed4(_Color.rgb * 0.32, 1), _OutlineMix);
            }
            ENDCG
        }

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color, _Rim, _Tint, _Emission;
            sampler3D _Skin, _SkinTo;
            float _SkinOn, _SkinMix;
            float _RimKeep, _TintAmt, _Hue, _Dim, _Posterize, _FurUV, _Cutoff, _TrueColour, _See;
            float _ShadeSoft, _Band2, _Spec, _Gloss, _Metal, _BC_Reflect;
            sampler2D _BumpMap, _OrmMap;
            float _Sat, _BumpAmt, _OrmAmt, _KeepColour, _LampAmt;
            fixed4 _LampTint;
            // the stage's own rim light (StageLighting: its colour, a its strength; from behind on one side and above) and how
            // far out the camera is (CameraRig: 0 close .. 1 far: more contrast and rim, so small fighters still read)
            // cloud shadows drifting over everything (StageAtmosphere: _BC_Cloud x strength, y tile size, zw drift)
            sampler2D _BC_CloudTex;
            float4 _BC_Cloud;
            float CloudShade(float3 wp) { return _BC_Cloud.y > 0 ? 1 - _BC_Cloud.x * smoothstep(0.42, 0.72, tex2D(_BC_CloudTex, wp.xz / _BC_Cloud.y + _BC_Cloud.zw).r) : 1; }
            fixed4 _BC_StageRim;
            float4 _BC_StageRimDir;
            float _BC_Fill;
            float4 _MainTex_TexelSize;
            float _BC_Smooth;                       // a look stage: the painted fighters lit smoothly (light added up as light)
            float4 _BC_Bounce;                      // ...the floor's light coming back up onto them (a: 1 / how high it reaches)
            samplerCUBE _BC_EnvCube;                // ...and the stage itself mirrored in their metal and gloss (StageReflection)
            float _BC_EnvAmt;
            float4 _BC_FillLight, _BC_FillDir, _BC_ShadowTint; // a stage's look profile (StageLighting): its fill light, its shade's colour
            // a stage's moving spotlights (StageSpots): diffuse light by the surface's facing (toon: stepped; wrap: half-lambert), and through
            // rimOut a rim on the edges turned toward them
            float4 _BC_SpotPos[6], _BC_SpotDir[6], _BC_SpotCol[6];
            float _BC_SpotN, _BC_Dark;
            float4 _BC_GlowAt, _BC_GlowCol; // a light carried through the dark: where, how far it reaches; its colour
            float3 StageSpots(float3 wp, float3 n, float3 v, float toon, float wrap, out float3 rimOut)
            {
                float3 d = 0;
                rimOut = 0;
                for (int s = 0; s < 6; s++)
                {
                    if (s >= (int)_BC_SpotN) break;
                    float3 L = _BC_SpotPos[s].xyz - wp;
                    float dist = length(L);
                    L /= max(dist, 1e-3);
                    float cosA = dot(-L, _BC_SpotDir[s].xyz);
                    if (cosA <= _BC_SpotDir[s].w || dist > _BC_SpotPos[s].w) continue; // (outside its cone: most of the screen)
                    float cone = smoothstep(_BC_SpotDir[s].w, _BC_SpotCol[s].w, cosA);
                    float nl = saturate(dot(n, L) * (1 - 0.5 * wrap) + 0.5 * wrap); // (wrap: a lamp low over the floor still lights it)
                    nl = lerp(nl, smoothstep(0.12, 0.28, nl), toon);
                    d += _BC_SpotCol[s].rgb * cone * nl;
                    rimOut += _BC_SpotCol[s].rgb * cone * pow(1 - saturate(dot(n, v)), 2.5) * saturate(dot(n, L) * 0.6 + 0.4);
                }
                return d;
            }
            fixed4 _DissolveGlow, _SpecCol;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 wn : TEXCOORD1;
                float3 wp : TEXCOORD2;
                SHADOW_COORDS(3)
                float3 wt : TEXCOORD4;
                float3 wb : TEXCOORD5;
            };
            v2f vert (appdata_tan v)
            {
                v2f o;
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.wt = UnityObjectToWorldDir(v.tangent.xyz);
                o.wb = cross(o.wn, o.wt) * v.tangent.w * unity_WorldTransformParams.w;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wp += FurOffset(o.wp, o.wn);
                o.pos = UnityWorldToClipPos(o.wp);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                // ink fur strokes shimmer along with the sway
                o.uv += _FurUV * float2(sin(_Time.y * 5.0 + o.wp.y * 0.3), cos(_Time.y * 4.0 + o.wp.x * 0.3)) * 0.004 * (1 + min(length(_FurVel.xyz), 6.0));
                TRANSFER_SHADOW(o);
                return o;
            }
            float3 hueShift (float3 c, float h)
            {
                const float3 k = float3(0.57735, 0.57735, 0.57735);
                float ca = cos(h * 6.2831853);
                return c * ca + cross(k, c) * sin(h * 6.2831853) + k * dot(k, c) * (1 - ca);
            }
            // Highlights past 0.8 ease toward 1 instead of clipping (a white keeps its shading).
            float3 shoulder (float3 x)
            {
                const float k = 0.8;
                float3 over = max(x - k, 0);
                return min(x, k) + (1 - k) * (1 - exp(-over / (1 - k)));
            }
            // The same on the brightest channel alone, the others following: the hue and saturation stay.
            float3 shoulderHue (float3 x)
            {
                float m = max(max(x.r, x.g), max(x.b, 1e-4));
                return x * (shoulder(m.xxx).x / m);
            }
            // All the light on a painted fighter: past 1 it eases to 1.18 at most, the shade a little lifted, its tint more than half gone.
            float3 calmLight (float3 x)
            {
                float m = max(dot(x, float3(0.299, 0.587, 0.114)), 1e-4);
                float to = m > 1 ? 1 + 0.18 * (1 - exp(-(m - 1) / 0.45)) : lerp(m, 1, 0.22);
                return lerp(x / m, float3(1, 1, 1), _BC_Smooth > 0 ? 0.45 : 0.6) * to; // (a look stage's light tints them a little more)
            }
            float3 toLin (float3 x) { return pow(max(x, 0), 2.2); }
            sampler2D _GlowMap;
            float _GlowAmt;
            fixed4 _Paint;
            float4 _Level; // glass with something in it (Morana's tank): above this it's empty
            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                float small = 0;
                if (_KeepColour > 0)
                {
                    // a painted fighter's fine grain (fur strokes, scratches) is only speckle a few pixels wide: small differences
                    // from the paint around it are evened out, more the smaller they are drawn; big ones (eyes, seams, edges) stay
                    float2 px = i.uv * _MainTex_TexelSize.zw, dx = ddx(px), dy = ddy(px);
                    small = saturate(0.25 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1)));
                    float3 soft = tex2Dbias(_MainTex, float4(i.uv, 0, 2)).rgb, dif = t.rgb - soft;
                    float big = smoothstep(0.05, 0.24, max(abs(dif.r), max(abs(dif.g), abs(dif.b))));
                    t.rgb = soft + dif * lerp(1 - 0.85 * small, 1, big);
                }
                if (_Cutoff > 0) clip(t.a * _Color.a - (_See > 0 ? 0.004 : _Cutoff)); // cut-out decals (eyes, mouths)
                float edge = 1;
                if (_Dissolve > 0) { edge = DissolveEdge(i.wp); clip(edge); }
                float3 c = t.rgb * _Color.rgb;
                if (_SkinOn > 0)
                {
                    float4 at = float4(saturate(c) * (31.0 / 32) + 0.5 / 32, 0);
                    c = lerp(c, tex3Dlod(_Skin, at).rgb, _SkinOn);
                    if (_SkinMix > 0) c = lerp(c, tex3Dlod(_SkinTo, at).rgb, _SkinMix);
                }
                c = hueShift(c, _Hue);
                float l = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(float3(l, l, l), c, _Sat);
                if (_Posterize > 0) c = floor(c * _Posterize + 0.5) / _Posterize; // (0: no steps, never a divide by 0)
                c = lerp(c, c * _Tint.rgb * 1.7, _TintAmt);
                c = saturate(c) * _Dim;
                c = lerp(c, _Paint.rgb, _Paint.a);
                float dry = 0;
                if (_Level.w > 0)
                {
                    float over = i.wp.y - _Level.y - (i.wp.x - _Level.x) * _Level.z;
                    dry = smoothstep(-0.25, 0.25, over / _Level.w);
                    float3 glass = lerp(float3(0.17, 0.18, 0.17), float3(0.40, 0.42, 0.38), saturate(dot(c, float3(0.299, 0.587, 0.114)))); // smoked glass, nothing behind it
                    c = lerp(saturate(c * (1 + 0.45 * (1 - smoothstep(0, 1, abs(over / _Level.w + 0.6))))), glass, dry); // (a bright line along the top of what's left)
                }
                // an inside face (Cull Off: the painted fighters, whose fur is loose clumps): seen through a gap between
                // them, drawn as the shade of a crevice rather than a hole to whatever is behind
                if (facing < 0) c *= 0.8; // (a touch darker than the outside: blends in, no dark line)
                float3 n = normalize(i.wn) * (facing < 0 ? -1 : 1);
                if (_BumpAmt > 0)
                {
                    // the model's normal map (plain RGB, OpenGL's green-up: not Unity's packed layout, so decoded here)
                    float3 tn = tex2Dbias(_BumpMap, float4(i.uv, 0, small)).rgb * 2 - 1;
                    tn.xy *= _BumpAmt * (1 - 0.3 * small);
                    n = normalize(tn.x * normalize(i.wt) + tn.y * normalize(i.wb) + max(tn.z, 0.05) * n);
                }
                float ao = 1, gloss = 1, metalMap = 1, lamp = 0;
                if (_OrmAmt > 0)
                {
                    float3 orm = tex2D(_OrmMap, i.uv).rgb; // r occlusion, g roughness, b metal (glTF)
                    ao = lerp(1, orm.r, _OrmAmt);
                    gloss = lerp(1, saturate(1.15 - orm.g), _OrmAmt);
                    metalMap = lerp(1, orm.b, _OrmAmt);
                    // full metal with no roughness at all, which no painted surface is: a lamp, giving its own light
                    lamp = smoothstep(0.86, 0.96, orm.b) * (1 - smoothstep(0.05, 0.14, orm.g)) * _OrmAmt * (1 - dry);
                }
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float nl = saturate(dot(n, L));
                float atten = SHADOW_ATTENUATION(i);
                float k = nl * atten;
                // the cel step (v1: hard at 0.3); _ShadeSoft widens it; _Band2 drops a darker tone in the deepest shade
                float band = _ShadeSoft > 0 ? lerp(0.55, 1.0, smoothstep(0.3 - _ShadeSoft, 0.3 + _ShadeSoft, k)) : ((k > 0.3) ? 1.0 : 0.55);
                if (_Band2 > 0) band *= lerp(1 - 0.22 * _Band2, 1, smoothstep(0.05, 0.12, nl));
                // the ambient, plus a look profile's fill (a wrapped light from its side), the shade leaning toward its shadow colour
                float3 ambT = ShadeSH9(float4(n, 1)) + _BC_FillLight.rgb * saturate(dot(n, _BC_FillDir.xyz) * 0.6 + 0.4);
                ambT *= lerp(float3(1, 1, 1), _BC_ShadowTint.rgb, _BC_ShadowTint.a * 0.7 * (1 - saturate(k * 3.3)));
                float3 light = _LightColor0.rgb * band * lerp(1, CloudShade(i.wp), step(0.3, k)) + ambT;
                if (_TrueColour > 0)
                {
                    float3 full = _LightColor0.rgb + ShadeSH9(float4(0, 1, 0, 1)); // the sunlit side's light
                    light *= 1.1 / max(dot(full, float3(0.299, 0.587, 0.114)), 0.001);
                }
                if (_BC_Smooth > 0 && _KeepColour > 0)
                {
                    // a look stage: a wide, even turn from lit to shaded instead of the cel step, the sun, the air and the floor's
                    // light added up as light. The broad shading follows the body more than the fine normal map (less grain).
                    float3 gn = normalize(i.wn) * (facing < 0 ? -1 : 1);
                    float3 sn = normalize(lerp(n, gn, 0.4));
                    float wrap = smoothstep(0, 1, saturate((dot(sn, L) + 0.3) / 1.3));
                    float up = saturate(0.5 - 0.5 * sn.y);
                    float3 floorLight = _BC_Bounce.rgb * up * exp(-max(i.wp.y, 0) * _BC_Bounce.a) * step(-12, i.wp.y);
                    float3 key = toLin(_LightColor0.rgb);
                    float3 sum = key * lerp(0.38, 1, wrap * atten * lerp(1, CloudShade(i.wp), 0.8)) + toLin(ambT) + floorLight;
                    sum *= lerp(0.62, 1, smoothstep(0.6, 0.98, dot(n, gn))); // creases: where the fine surface turns away from the body's own
                    float whole = dot(key + toLin(ShadeSH9(float4(0, 1, 0, 1))), float3(0.299, 0.587, 0.114));
                    light = pow(max(sum * 1.4 / max(whole, 0.001), 1e-5), 1 / 2.2);
                }
                float3 spotRim;
                light += StageSpots(i.wp, n, normalize(_WorldSpaceCameraPos - i.wp), 1, 0, spotRim);
                if (_KeepColour > 0) light = lerp(light, calmLight(light), _KeepColour);
                float3 lit = c * light * ao;
                if (_TrueColour > 0) lit = lerp(shoulder(lit), shoulderHue(lit), _KeepColour);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float fres = 1 - saturate(dot(n, v));
                float rim = pow(fres, 2.4);
                float refl = _BC_Reflect;
                if (_Metal > 0)
                {
                    // a sheen of the sky and ground (the ambient's gradient) at grazing angles, and a bright streak of the sun
                    float3 env = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, n.y * 0.5 + 0.5) * 1.4;
                    float3 r = reflect(-v, n);
                    // (the stage lies behind them: what faces the camera mirrors it as if it went all the way round)
                    if (_BC_EnvAmt > 0) env = lerp(env, texCUBElod(_BC_EnvCube, float4(r.x, r.y, abs(r.z), 1 + 4 * (1 - gloss))).rgb * 1.5, _BC_EnvAmt);
                    env += _LightColor0.rgb * pow(saturate(dot(r, L)), 10) * 0.8 * atten;
                    float m = _Metal * refl * metalMap;
                    lit = lit * (1 - 0.3 * m) + env * c * m * (0.35 + 0.65 * fres);
                }
                if (_Spec > 0)
                {
                    // a toon specular: a stepped highlight where the sun bounces toward the eye, gone in the shade
                    float3 h = normalize(L + v);
                    float sp = pow(saturate(dot(n, h)), _Gloss * lerp(0.25, 1.5, gloss));
                    sp = smoothstep(0.45, 0.6 + _ShadeSoft, sp) * step(0.3, k + 0.05);
                    lit += _SpecCol.rgb * _LightColor0.rgb * sp * _Spec * refl * gloss * gloss;
                }
                // the stage's rim: from its side and above, strongest on the edges facing it (Smash's directional rim)
                float face = saturate(dot(n, _BC_StageRimDir.xyz) * 0.7 + 0.3) * _RimKeep;
                // (a painted fighter's: a thin line, half as strong, mixed with the paint under it)
                float3 rimCol = lerp(float3(1, 1, 1), 0.3 + 0.7 * c, _KeepColour) * lerp(1, 0.75, _KeepColour);
                if (_BC_GlowAt.w > 0)
                {
                    float3 gd = _BC_GlowAt.xyz - i.wp;
                    float gl = length(gd), ga = saturate(1 - gl / _BC_GlowAt.w);
                    lit = lit * (1 - _BC_Dark) + c * _BC_GlowCol.rgb * _BC_Dark * ga * sqrt(ga) * saturate(dot(n, gd / max(gl, 0.001)) * 0.6 + 0.4) * (_LampAmt > 0 ? 0.10 : 1); // (whoever carries it stays dark but for it)
                }
                else lit *= 1 - _BC_Dark; // (a cutscene with the lights out: SceneLight.cs; rims, lamps and glowing parts are left)
                float3 before = lit;
                lit += _BC_StageRim.rgb * _BC_StageRim.a * pow(fres, 2.0 + 2.0 * _KeepColour) * face * (1 + 0.8 * _BC_Fill) * atten * 0.5
                     + _BC_StageRim.rgb * _BC_StageRim.a * pow(fres, 3.0 + 1.5 * _KeepColour) * face * 0.35;
                lit += _Rim.rgb * pow(rim, 1 + 0.7 * _KeepColour) * _RimKeep * 1.1 * (1 + 0.5 * _BC_Fill) * (1 - _BC_Dark);
                lit += spotRim * 0.7 * _RimKeep; // (a spotlight on a fighter: its edges catch it)
                if (_KeepColour > 0) lit = before + (lit - before) * rimCol;
                lit += _Emission.rgb + tex2D(_GlowMap, i.uv).rgb * _GlowAmt * (1 - _Paint.a) * (1 - dry);
                if (lamp > 0) lit = lerp(lit, lerp(c, dot(c, float3(0.3, 0.55, 0.15)) * 1.25 * _LampTint.rgb, saturate(3 * (1 - min(_LampTint.r, min(_LampTint.g, _LampTint.b))))) * (1.45 + 0.2 * sin(_Time.y * 3.1) + _LampAmt) + 0.06, lamp); // (breathing slowly)
                if (_LampAmt > 1.7) // (past that the spots blaze, white in the middle, with their light lying on the skin round them; the rest of it stays its own colour)
                {
                    float hot = saturate((_LampAmt - 1.7) * 0.4);
                    lit += c * _LampTint.rgb * (0.30 + 0.25 * hot) * (1 - lamp) + float3(0.05, 0.35, 1.0) * pow(fres, 1.6) * (0.35 + 0.9 * hot);
                    lit = lerp(lit, lerp(float3(0.35, 0.85, 1.0), float3(1, 1, 1), hot) * (4 + 14 * hot), saturate(lamp * 4.0));
                }
                // far out: a little more contrast round the middle tones
                if (_BC_Fill > 0) lit = lerp(lit, saturate((lit - 0.42) * 1.16 + 0.42), _BC_Fill * 0.6);
                if (_Dissolve > 0) lit += _DissolveGlow.rgb * (1 - saturate(edge / 0.05)) * 1.5; // the glowing edge
                return fixed4(lit, _See > 0 ? t.a * _Color.a : 1);
            }
            ENDCG
        }

        // Shadows respect cut-outs too, so decal cards don't cast square shadows on the face.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Cutoff;
            struct v2f { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; float3 wp : TEXCOORD2; };
            v2f vert (appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                if (_Cutoff > 0) clip(tex2D(_MainTex, i.uv).a * _Color.a - _Cutoff);
                if (_Dissolve > 0) clip(DissolveEdge(i.wp));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "Legacy Shaders/VertexLit"
}
