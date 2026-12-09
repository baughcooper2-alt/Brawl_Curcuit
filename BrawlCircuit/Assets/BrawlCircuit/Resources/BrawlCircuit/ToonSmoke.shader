// Toon smoke puffs (Smash Ultimate style), drawn by PuffBatch: every puff is one camera-facing quad in a shared mesh.
// The quad is rounded into a lumpy cloud, shaded as a ball in two tones lit from the upper left (its lit and shadow
// colours come per puff), and eaten away by noise as it ages (_erode 0 -> 1): it breaks up from its edge into its
// middle instead of fading, with a darker band along the edge as it goes. Opaque cut-out, so puffs need no sorting
// (the faint batch, _ZWrite 0 in the transparent queue, is see-through: the hot smoke off a fighter at high percent).
//
// Vertex data (PuffBatch.Rebuild): POSITION the puff's centre, TEXCOORD0 (corner x, corner y, radius, rotation),
// TEXCOORD1 (erode, seed), COLOR its lit colour and opacity, TEXCOORD2 its shadow colour.
Shader "BrawlCircuit/ToonSmoke"
{
    Properties
    {
        _LightDir ("Light (view space)", Vector) = (-0.45, 0.75, 0.5, 0)
        _Band ("Shadow Band", Float) = 0
        _EdgeDark ("Edge Darkening", Float) = 0.2
        [Enum(Off, 0, On, 1)] _ZWrite ("Z Write", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite [_ZWrite]
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _LightDir;
            float _Band, _EdgeDark;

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
                float2 c = i.uv;
                float2 p = float2(c.x * i.puff.z - c.y * i.puff.w, c.x * i.puff.w + c.y * i.puff.z); // turned by the puff's rotation
                float r = length(c);
                float ang = atan2(p.y, p.x);
                // a round cloud, its outline just slightly uneven (different for every puff)
                float rim = 0.92 + 0.03 * sin(ang * 5 + seed * 6.283) + 0.02 * sin(ang * 8 - seed * 11.0);
                float d = 1 - r / rim; // > 0 inside the outline, 1 at the middle
                float n = vnoise(p * 2.2 + seed * 17.0) * 0.65 + vnoise(p * 5.1 - seed * 9.0) * 0.35;
                // what's left of it: mostly by how near the middle (so it stays round as it shrinks), a little by the
                // noise for a ragged edge (below 0 outside the outline: clamped to 0 there, a fresh puff's whole quad
                // would show at half alpha)
                float v = min(d * 2, 1) * 0.75 + n * 0.25 * saturate(d * 8);
                float left = v - erode;
                float aa = max(fwidth(v), 1e-4);
                float alpha = saturate(left / aa + 0.5);
                clip(alpha - 0.02);

                // shaded as a ball: two tones with a slightly ragged border, lit from _LightDir
                float2 q = c / rim;
                float3 nrm = normalize(float3(q, sqrt(saturate(1 - dot(q, q))) + 0.15));
                float ndl = dot(nrm, normalize(_LightDir.xyz)) + (n - 0.5) * 0.12;
                float bw = max(fwidth(ndl), 1e-3);
                float band = smoothstep(_Band - bw, _Band + bw, ndl);
                fixed3 col = lerp(i.shade, i.lit.rgb, band);
                // a darker line along the edge being eaten away (a cartoon cloud's outline)
                col *= 1 - _EdgeDark * (1 - saturate(left / 0.07));
                return fixed4(col, alpha * i.lit.a);
            }
            ENDCG
        }
    }
}
