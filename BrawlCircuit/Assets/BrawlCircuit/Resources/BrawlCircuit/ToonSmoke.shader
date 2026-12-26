// Toon smoke puffs (Smash Ultimate style), drawn by PuffBatch: every puff is one camera-facing quad in a shared mesh.
// The quad becomes a cartoon cloud: nine billows, each shaded as a ball lit from the upper left (its lit and shadow colours
// come per puff), soft at the edge. As it ages (_erode 0 -> 1) the billows shrink one by one and the air pulls them into
// wisps, so it breaks up instead of fading. Drawn far to near without writing depth (PuffBatch sorts them).
//
// Vertex data (PuffBatch.Rebuild): POSITION the puff's centre, TEXCOORD0 (corner x, corner y, radius, rotation),
// TEXCOORD1 (erode, seed), COLOR its lit colour and opacity, TEXCOORD2 its shadow colour.
Shader "BrawlCircuit/ToonSmoke"
{
    Properties
    {
        _LightDir ("Light (view space)", Vector) = (-0.45, 0.75, 0.5, 0)
        _Band ("Shadow Band", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-1" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _LightDir;
            float _Band;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 corner : TEXCOORD0;
                float4 puff : TEXCOORD1;
                float4 shade : TEXCOORD2;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;      // -1..1 across the quad
                float4 puff : TEXCOORD1;    // erode, seed, cos(rot), sin(rot)
                fixed3 shade : TEXCOORD2;
                fixed4 lit : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                // billboard: the corner offset is added in view space, so the quad always faces the camera
                float3 vp = UnityObjectToViewPos(v.vertex.xyz) + float3(v.corner.xy * v.corner.z, 0);
                o.pos = mul(UNITY_MATRIX_P, float4(vp, 1));
                // as deep as its nearest side: a cloud on the floor rests on it instead of being cut flat by it
                float4 near = mul(UNITY_MATRIX_P, float4(vp + float3(0, 0, v.corner.z * 0.9), 1));
                o.pos.z = near.z / near.w * o.pos.w;
                o.uv = v.corner.xy;
                o.puff = float4(v.puff.x, v.puff.y, cos(v.corner.w), sin(v.corner.w));
                o.shade = v.shade.rgb;
                o.lit = v.color;
                return o;
            }

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float vnoise (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float erode = i.puff.x, seed = i.puff.y;
                float2 p = i.uv;
                float turn = atan2(i.puff.w, i.puff.z);
                // the air it's in: the older it is, the more it's pulled about
                float n = vnoise(p * 2.6 + float2(seed * 17.0, erode * 0.8 - seed * 9.0)) - 0.5;
                float n2 = vnoise(p * 6.0 + float2(seed * 7.0, seed * 3.0 + erode)) - 0.5;
                float wob = 0.16 + 0.75 * erode;
                float2 q = p + float2(n + n2 * 0.35, n2 * 0.45 - n * 0.6) * wob;
                // the billows: one in the middle, eight round it, each a ball of its own
                float d = 9, top = -9;
                float3 nrm = float3(0, 0, 1);
                [unroll] for (int k = 0; k < 9; k++)
                {
                    float3 h = frac(abs(sin(float3(seed * 91.7 + k * 12.9 + 1.0, seed * 57.3 + k * 7.7 + 2.0, seed * 33.1 + k * 3.3 + 3.0))) * 43758.5453);
                    float ang = turn + (k + 0.7 * (h.x - 0.5)) * 0.7854, away = k == 0 ? 0 : (0.42 + 0.13 * h.y) * (1 + 0.18 * erode);
                    float2 c = q - float2(cos(ang), sin(ang) * 0.92) * away;
                    float r = k == 0 ? 0.44 * (1 - 0.9 * pow(max(erode, 1e-4), 1.6)) : (0.23 + 0.13 * h.z) * saturate(1.1 - erode * (0.75 + 0.75 * h.x));
                    float l = length(c), s = l - r;
                    float t = saturate(0.5 + 0.5 * (d - s) / 0.05);
                    d = lerp(d, s, t) - 0.05 * t * (1 - t);
                    float z = sqrt(max(0, r * r - l * l)), high = z + (k == 0 ? 0 : 0.16 * h.z);
                    if (r > 0.01 && high > top && l < r * 1.25) { top = high; nrm = float3(c, z) / r; }
                }
                float alpha = smoothstep(0.02 + 0.03 * erode, -0.05 - 0.1 * erode, d + erode * erode * 0.12) * (1 - 0.5 * smoothstep(0.6, 1, erode));
                clip(alpha - 0.01);
                // lit from _LightDir: each billow by itself, and the whole of it as one ball
                float3 light = normalize(_LightDir.xyz);
                float whole = dot(p, light.xy) + 0.6 * light.z * sqrt(saturate(1 - dot(p, p)));
                float band = smoothstep(_Band, _Band + 0.5, dot(nrm, light) * 0.65 + whole * 0.6 + n * 0.2);
                return fixed4(lerp(i.shade, i.lit.rgb, band), alpha * i.lit.a);
            }
            ENDCG
        }
    }
}
