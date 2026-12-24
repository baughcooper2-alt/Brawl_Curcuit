// The sea of Scourge's Final Smash (KrakenScene.cs): dark and choppy, opaque, over a flat grid (its y is up, model units are the
// game's). The waves are made here: four crossing swells, sharpened at the top, higher away from the stage; foam where they peak
// and where they're steep, a cold sheen off the sky, lost in the murk far out. _Lit: a flash of lightning over it.
Shader "BrawlCircuit/Sea"
{
    Properties
    {
        _T ("Time", Float) = 0
        _Lit ("Lightning", Float) = 0
        _Height ("Wave height (by the stage, far out)", Vector) = (2.6, 9, 0, 0)
        _Deep ("In the troughs", Color) = (0.012, 0.040, 0.068, 1)
        _Face ("On the faces", Color) = (0.045, 0.16, 0.20, 1)
        _Sky ("Sheen", Color) = (0.30, 0.38, 0.44, 1)
        _Foam ("Foam", Color) = (0.72, 0.84, 0.86, 1)
        _Murk ("Far out", Color) = (0.16, 0.20, 0.25, 1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+50" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _T, _Lit;
            float4 _Height;
            fixed4 _Deep, _Face, _Sky, _Foam, _Murk;
            struct v2f { float4 pos : SV_POSITION; float3 p : TEXCOORD0; float3 wp : TEXCOORD1; };
            static const float2 Dir[4] = { float2(0.86, -0.51), float2(-0.64, -0.77), float2(0.25, -0.97), float2(-0.98, 0.2) };
            static const float4 Swell[4] = { float4(0.036, 1.5, 1.0, 0), float4(0.061, 2.1, 0.62, 1.7), float4(0.108, 2.9, 0.34, 4.1), float4(0.187, 3.8, 0.17, 2.3) };
            float High(float2 q) { return lerp(_Height.x, _Height.y, smoothstep(40, 190, max(abs(q.x) * 0.55, q.y))); }
            float Wave(float2 q)
            {
                float y = 0;
                for (int k = 0; k < 4; k++)
                {
                    float s = sin(dot(q, Dir[k]) * Swell[k].x + _T * Swell[k].y + Swell[k].w);
                    y += (1 - abs(s) * 1.0 + s * 0.35 - 0.36) * Swell[k].z; // (peaked crests, broad troughs)
                }
                return y;
            }
            v2f vert (appdata_base v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                p.y += Wave(p.xz) * High(p.xz);
                o.p = p;
                o.wp = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 q = i.p.xz;
                float e = 0.9, h = Wave(q), high = High(q);
                float2 slope = float2(Wave(q + float2(e, 0)) - h, Wave(q + float2(0, e)) - h) * high / e;
                float2 r = q * 0.55;
                slope += 0.16 * float2(sin(r.x * 1.3 + r.y * 0.7 + _T * 3.1) + sin(r.x * 0.6 - r.y * 1.7 - _T * 2.3), cos(r.y * 1.1 - r.x * 0.9 + _T * 2.7));
                float3 n = normalize(float3(-slope.x, 1, -slope.y));
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float fres = pow(1 - saturate(dot(n, v)), 4);
                float3 c = lerp(_Deep.rgb, _Face.rgb, saturate(h * 0.45 + 0.45) * saturate(0.55 + slope.y * 1.4));
                c = lerp(c, _Sky.rgb, saturate(fres * 0.8));
                float crest = smoothstep(0.95, 1.45, h + 0.22 * sin(q.x * 0.9 + q.y * 0.4 + _T * 2) + 0.18 * sin(q.x * 2.3 - q.y * 1.9 - _T * 3));
                c = lerp(c, _Foam.rgb, step(0.35, crest) * (0.45 + 0.4 * crest));
                c += _Lit * float3(0.55, 0.68, 0.85) * (0.12 + 0.75 * fres + 0.3 * crest);
                float away = smoothstep(120, 430, i.p.z);
                c = lerp(c, _Murk.rgb * (1 + _Lit), away * 0.85);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
