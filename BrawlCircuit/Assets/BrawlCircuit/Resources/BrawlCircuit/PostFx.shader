// Brawl Circuit post-processing (Built-in Render Pipeline, LDR gamma): PostFx.cs runs these passes on the match camera.
//   0 bloom prefilter: the bright pixels past _Params.x (soft knee _Params.y), downsampled 2x
//   1 bloom downsample (4-tap box)        2 bloom upsample (tent) added onto the level above (_Lower)
//   3 composite: + bloom (_BloomTex, _Params.z strength, _BloomTint) * ambient occlusion (_AoTex, _Params.w on),
//     grade (_GradeA: exposure, contrast, saturation, warmth; _GradeB: lift, vignette, shoulder, aspect)
//   4 FXAA (3.11-style, luma edge blend)  5 ambient occlusion from _CameraDepthNormalsTexture (half res)
//   6 ambient occlusion blur (depth-aware, 4 taps)
//   7 light shafts prefilter: the bright pixels past the fighters (_CameraDepthTexture beyond _Shaft.z), nearer the light
//     (_Shaft.xy, uv) brighter    8 light shafts: a radial smear toward the light (_Shaft.z its length)
//   9 sharpen (after FXAA: _Sharpen)
// The composite also: depth fog toward _FogColor and calm (a softened, less saturated scenery) past the fighters
// (_FogParams: start, end, fog, calm), + the shafts (_ShaftTex, _ShaftColor, _Shaft.w), split toning (_Tone, _ShadowTint,
// _HighTint), lift / gamma / gain curves (_Lift, _InvGamma, _Gain; _Gain.w on), a colour lookup strip (_LutTex,
// _LutParams: size, amount, black and white)
Shader "BrawlCircuit/PostFx"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex; float4 _MainTex_TexelSize;
        sampler2D _Lower; float4 _Lower_TexelSize;
        sampler2D _BloomTex, _AoTex;
        sampler2D _CameraDepthNormalsTexture;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        sampler2D _ShaftTex, _LutTex;
        float4 _FogParams, _Shaft, _LutParams;
        fixed4 _FogColor, _ShaftColor, _ShadowTint, _HighTint;
        float _Tone, _Sharpen;
        float _Hdr; // 1: the picture holds light above white (a look stage): it rolls off toward white here instead of clipping
        float4 _Lift, _InvGamma, _Gain; // a look's curves (_Gain.w: on)
        float SceneDepth(float2 uv2) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv2)); }
        // a colour through a lookup strip: N slices of N x N (blue picks the slice), green up each slice
        float3 ApplyLut(float3 c)
        {
            float N = _LutParams.x;
            float b = c.b * (N - 1), s0 = floor(b), s1 = min(s0 + 1, N - 1), t = b - s0;
            float u = c.r * (N - 1) + 0.5, v = (c.g * (N - 1) + 0.5) / N;
            float3 a0 = tex2D(_LutTex, float2((s0 * N + u) / (N * N), v)).rgb;
            float3 a1 = tex2D(_LutTex, float2((s1 * N + u) / (N * N), v)).rgb;
            return lerp(a0, a1, t);
        }
        float4 _Params, _GradeA, _GradeB, _AoParams;
        float4 _Wave, _Fx; // the hit punch. _Wave: centre uv, radius (screen heights), bend (uv). _Fx: colour fringe, impact frame, aspect, glitch
        fixed4 _BloomTint;

        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
        v2f vert (appdata_img v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord;
            o.uv2 = v.texcoord; // for the camera's own textures (depth + normals), which may be the other way up
            #if UNITY_UV_STARTS_AT_TOP
            if (_MainTex_TexelSize.y < 0) o.uv2.y = 1 - o.uv2.y;
            #endif
            return o;
        }
        float Luma(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

        // Highlights past k ease toward 1 instead of clipping (the Toon shader's shoulder).
        float3 Shoulder(float3 x, float k)
        {
            float3 over = max(x - k, 0);
            return min(x, k) + (1 - k) * (1 - exp(-over / (1 - k)));
        }

        float4 Box4(sampler2D t, float2 uv, float2 texel)
        {
            float4 d = texel.xyxy * float4(-1, -1, 1, 1);
            return (tex2D(t, uv + d.xy) + tex2D(t, uv + d.zy) + tex2D(t, uv + d.xw) + tex2D(t, uv + d.zw)) * 0.25;
        }
        ENDCG

        // 0: prefilter
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float3 c = max(Box4(_MainTex, i.uv, _MainTex_TexelSize.xy).rgb, 0);
                float br = max(c.r, max(c.g, c.b));
                if (_Hdr > 0) { c *= min(1, 1.4 / max(br, 1e-4)); br = min(br, 1.4); } // (stacked effects: no runaway glow)
                float thr = _Params.x, knee = _Params.y * thr;
                float soft = clamp(br - thr + knee, 0, 2 * knee);
                soft = soft * soft / (4 * knee + 1e-4);
                float w = max(soft, br - thr) / max(br, 1e-4);
                return fixed4(c * w, 1);
            }
            ENDCG
        }
        // 1: downsample
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target { return Box4(_MainTex, i.uv, _MainTex_TexelSize.xy); }
            ENDCG
        }
        // 2: upsample (tent) + this level
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float2 t = _Lower_TexelSize.xy;
                float4 d = t.xyxy * float4(1, 1, -1, 0);
                float4 s = tex2D(_Lower, i.uv - d.xy) + tex2D(_Lower, i.uv - d.wy) * 2 + tex2D(_Lower, i.uv - d.zy)
                         + tex2D(_Lower, i.uv + d.zw) * 2 + tex2D(_Lower, i.uv) * 4 + tex2D(_Lower, i.uv + d.xw) * 2
                         + tex2D(_Lower, i.uv + d.zy) + tex2D(_Lower, i.uv + d.wy) * 2 + tex2D(_Lower, i.uv + d.xy);
                return tex2D(_MainTex, i.uv) + s / 16;
            }
            ENDCG
        }
        // 3: composite
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                if (_Fx.w > 0)                                                        // glitch: rows of the picture jump sideways
                {
                    float h = frac(sin(floor(uv.y * 46) * 12.9898 + floor(_Time.y * 24) * 78.233) * 43758.5453);
                    uv.x += (h - 0.87) * 0.16 * step(0.74, h) * _Fx.w;
                }
                if (_Wave.w > 0)                                                      // shockwave: a ring pushing the picture outward
                {
                    float2 d = (uv - _Wave.xy) * float2(_Fx.z, 1);
                    float dist = max(length(d), 1e-4);
                    float band = (dist - _Wave.z) / 0.05;
                    uv -= (d / dist) / float2(_Fx.z, 1) * exp(-band * band) * _Wave.w;
                }
                float3 c = tex2D(_MainTex, uv).rgb;
                if (_Fx.x > 0)                                                        // colour fringe, growing toward the edges
                {
                    float2 off = (uv - 0.5) * _Fx.x;
                    c.r = tex2D(_MainTex, uv + off).r;
                    c.b = tex2D(_MainTex, uv - off).b;
                }
                if (_Fx.w > 0)                                                        // ...with a colour split and scanlines
                {
                    c.r = tex2D(_MainTex, uv + float2(0.006 * _Fx.w, 0)).r;
                    c.b = tex2D(_MainTex, uv - float2(0.006 * _Fx.w, 0)).b;
                    c *= 1 - 0.14 * _Fx.w * step(0.5, frac(i.uv.y * _ScreenParams.y * 0.25));
                }
                if (_Hdr > 0) c = max(c, 0);
                if (_Params.w > 0.5)
                {
                    float occ = tex2D(_AoTex, uv).r; // 1 open, 0 fully shaded
                    c *= lerp(1 - _AoParams.y, 1, occ);
                }
                if (_Params.z > 0) c += tex2D(_BloomTex, uv).rgb * _BloomTint.rgb * _Params.z;
                if (_FogParams.z > 0 || _FogParams.w > 0)                            // the air past the fighters
                {
                    float dz = SceneDepth(i.uv2);
                    float behind = saturate((dz - _FogParams.x) / 220);             // (the scenery behind them, eased in)
                    float lc = Luma(c);
                    c = lerp(c, lerp(float3(lc, lc, lc), c, 0.78) * 0.93 + 0.035, behind * _FogParams.w); // calm: softer, less colourful
                    float f = saturate((dz - _FogParams.x) / max(1, _FogParams.y - _FogParams.x));
                    c = lerp(c, _FogColor.rgb, f * f * (3 - 2 * f) * _FogParams.z);  // depth fog toward the stage's air
                }
                if (_Shaft.w > 0) c += tex2D(_ShaftTex, uv).rgb * _ShaftColor.rgb * _Shaft.w;
                // the grade
                c *= _GradeA.x;                                                       // exposure
                float3 warm = _GradeA.w >= 0 ? lerp(1, float3(1.07, 0.99, 0.90), _GradeA.w) : lerp(1, float3(0.90, 0.97, 1.08), -_GradeA.w);
                c *= warm;                                                            // warmth
                c = (c - 0.5) * _GradeA.y + 0.5;                                      // contrast
                float l = Luma(c);
                c = lerp(float3(l, l, l), c, _GradeA.z);                              // saturation
                c = lerp(c, 1, _GradeB.x * (1 - saturate(l * 2)));                    // lift: the blacks up a little
                if (_Gain.w > 0) c = pow(max(c * _Gain.rgb + _Lift.rgb * (1 - c), 0), _InvGamma.rgb); // lift / gamma / gain
                if (_Hdr > 0)                                                         // the roll-off: hot light pales toward white, softly
                {
                    float hot = max(c.r, max(c.g, c.b));
                    c = lerp(c, hot.xxx, 0.08 * saturate((hot - 1.1) * 0.5));
                    // half by its strongest channel (keeps the hue), half each channel by itself (gold brightens to yellow, not orange)
                    c = lerp(c * Shoulder(hot.xxx, 0.8).r / max(hot, 1e-4), Shoulder(c, 0.8), 0.5);
                }
                else if (_GradeB.z > 0) c = lerp(c, Shoulder(c, 0.86), _GradeB.z);    // shoulder
                float2 q = (i.uv - 0.5) * float2(_GradeB.w, 1) * 1.15;
                c *= 1 - _GradeB.y * smoothstep(0.55, 1.45, length(q));              // vignette
                if (_Tone > 0)                                                        // split toning: the stage's colours
                {
                    float lt = saturate(Luma(c));
                    c = lerp(c, c * _ShadowTint.rgb, _Tone * (1 - lt));
                    c = lerp(c, c * _HighTint.rgb, _Tone * lt * 0.6);
                }
                if (_LutParams.y > 0) c = lerp(c, ApplyLut(saturate(c)), _LutParams.y); // the stage's lookup table
                if (_LutParams.z > 0.5) { float mv = Luma(saturate(c)); c = float3(mv, mv, mv); } // the black-and-white check
                if (_Fx.y > 0)                                                        // impact frame: stark black and white
                {
                    float m = saturate((Luma(saturate(c)) - 0.45) * 3.2 + 0.5);
                    c = lerp(c, float3(m, m, m), _Fx.y);
                }
                return fixed4(saturate(c), 1);
            }
            ENDCG
        }
        // 4: FXAA
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define FXAA_SPAN_MAX 8.0
            #define FXAA_REDUCE_MUL (1.0 / 8.0)
            #define FXAA_REDUCE_MIN (1.0 / 128.0)
            fixed4 frag (v2f i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy;
                float3 rgbNW = tex2D(_MainTex, i.uv + float2(-1, -1) * t).rgb;
                float3 rgbNE = tex2D(_MainTex, i.uv + float2(1, -1) * t).rgb;
                float3 rgbSW = tex2D(_MainTex, i.uv + float2(-1, 1) * t).rgb;
                float3 rgbSE = tex2D(_MainTex, i.uv + float2(1, 1) * t).rgb;
                float3 rgbM = tex2D(_MainTex, i.uv).rgb;
                float lNW = Luma(rgbNW), lNE = Luma(rgbNE), lSW = Luma(rgbSW), lSE = Luma(rgbSE), lM = Luma(rgbM);
                float lMin = min(lM, min(min(lNW, lNE), min(lSW, lSE)));
                float lMax = max(lM, max(max(lNW, lNE), max(lSW, lSE)));
                float2 dir = float2(-((lNW + lNE) - (lSW + lSE)), (lNW + lSW) - (lNE + lSE));
                float dirReduce = max((lNW + lNE + lSW + lSE) * 0.25 * FXAA_REDUCE_MUL, FXAA_REDUCE_MIN);
                float rcp = 1.0 / (min(abs(dir.x), abs(dir.y)) + dirReduce);
                dir = clamp(dir * rcp, -FXAA_SPAN_MAX, FXAA_SPAN_MAX) * t;
                float3 a = 0.5 * (tex2D(_MainTex, i.uv + dir * (1.0 / 3.0 - 0.5)).rgb + tex2D(_MainTex, i.uv + dir * (2.0 / 3.0 - 0.5)).rgb);
                float3 b = a * 0.5 + 0.25 * (tex2D(_MainTex, i.uv + dir * -0.5).rgb + tex2D(_MainTex, i.uv + dir * 0.5).rgb);
                float lB = Luma(b);
                return fixed4((lB < lMin || lB > lMax) ? a : b, 1);
            }
            ENDCG
        }
        // 5: ambient occlusion
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // view-space position of a pixel (uv the camera's way up) at linear depth d (0..1 of the far plane)
            float3 ViewPos(float2 uv, float d)
            {
                float2 tanFov = float2(1 / unity_CameraProjection._11, 1 / unity_CameraProjection._22);
                float z = d * _ProjectionParams.z;
                return float3((uv * 2 - 1) * tanFov * z, -z);
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float d; float3 n;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, i.uv2), d, n);
                if (d >= 0.999) return 1;
                float3 p = ViewPos(i.uv2, d);
                float zw = d * _ProjectionParams.z;
                float fade = 1 - saturate((zw - _AoParams.z) / _AoParams.w); // (the far set: left alone)
                if (fade <= 0) return 1;
                float R = _AoParams.x;
                // the radius on screen (uv) for R world units at this depth
                float2 ruv = R * float2(unity_CameraProjection._11, unity_CameraProjection._22) / zw * 0.5;
                // a per-pixel turn of the sample ring (interleaved gradient noise) so the pattern blurs out
                float2 px = i.uv * _MainTex_TexelSize.zw * 2;
                float a0 = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))) * 6.2831853;
                float occ = 0;
                const int N = 8;
                [unroll] for (int k = 0; k < N; k++)
                {
                    float a = a0 + k * (6.2831853 / N);
                    float r = (k + 0.5) / N; r = sqrt(r);
                    float2 o = float2(cos(a), sin(a)) * ruv * r;
                    float2 suv = i.uv2 + o;
                    if (any(suv < 0) || any(suv > 1)) continue;
                    float sd; float3 sn;
                    DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, suv), sd, sn);
                    float3 sp = ViewPos(suv, sd);
                    float3 v = sp - p;
                    float len = length(v);
                    float h = dot(n, v / max(len, 1e-4)) - 0.08;             // how far above the surface the sample sits
                    occ += saturate(h) * saturate(1 - len * len / (R * R * 2.5)); // nearer samples count more
                }
                occ = occ / N * 1.6;
                return 1 - saturate(occ) * fade;
            }
            ENDCG
        }
        // 6: AO blur (depth-aware)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float d0 = DecodeFloatRG(tex2D(_CameraDepthNormalsTexture, i.uv2).zw);
                float2 t = _MainTex_TexelSize.xy;
                float sum = tex2D(_MainTex, i.uv).r * 2, wsum = 2;
                float2 offs[4] = { float2(1.5, 0), float2(-1.5, 0), float2(0, 1.5), float2(0, -1.5) };
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 o = offs[k] * t;
                    float d = DecodeFloatRG(tex2D(_CameraDepthNormalsTexture, i.uv2 + o).zw);
                    float w = saturate(1 - abs(d - d0) * 400);
                    sum += tex2D(_MainTex, i.uv + o).r * w;
                    wsum += w;
                }
                return sum / wsum;
            }
            ENDCG
        }
        // 7: light shafts prefilter
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float dz = SceneDepth(i.uv2);
                float far = step(_Shaft.z, dz);                                       // only what's past the fighters lets light through
                float3 c = tex2D(_MainTex, i.uv).rgb;
                float l = Luma(c);
                float aspect = _MainTex_TexelSize.z / max(_MainTex_TexelSize.w, 1);
                float near = exp(-length((i.uv - _Shaft.xy) * float2(aspect, 1)) * 2.2);
                return fixed4(c * smoothstep(_Shaft.w - 0.3, _Shaft.w, l) * far * near, 1);
            }
            ENDCG
        }
        // 8: light shafts, smeared toward the light
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float2 d = (_Shaft.xy - i.uv) * _Shaft.z / 16;
                float2 uv = i.uv;
                float3 acc = 0; float wsum = 0, decay = 1;
                [unroll] for (int k = 0; k < 16; k++)
                {
                    acc += tex2D(_MainTex, uv).rgb * decay;
                    wsum += decay;
                    uv += d;
                    decay *= 0.93;
                }
                return fixed4(acc / wsum * 1.6, 1);
            }
            ENDCG
        }
        // 9: sharpen
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy;
                float3 c = tex2D(_MainTex, i.uv).rgb;
                float3 up = tex2D(_MainTex, i.uv + float2(0, t.y)).rgb, dn = tex2D(_MainTex, i.uv - float2(0, t.y)).rgb;
                float3 rt = tex2D(_MainTex, i.uv + float2(t.x, 0)).rgb, lf = tex2D(_MainTex, i.uv - float2(t.x, 0)).rgb;
                float3 sh = c + (c - (up + dn + rt + lf) * 0.25) * _Sharpen;
                // (kept within the neighbours' range so edges don't ring)
                float3 lo = min(c, min(min(up, dn), min(rt, lf))), hi = max(c, max(max(up, dn), max(rt, lf)));
                return fixed4(clamp(sh, lo, hi), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
