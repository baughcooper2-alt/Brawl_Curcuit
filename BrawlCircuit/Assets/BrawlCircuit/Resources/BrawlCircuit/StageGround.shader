// A living stage's ground / water (LivingStage): a real 3D surface wearing the painting. Every point is coloured from
// where the painting shows it as seen from the stage's reference eye (_Eye, a typical camera): the point's ray from
// the eye carried on to the painting's plane (_PlaneZ, the canvas rect _Rect there). From that eye the ground is
// exactly the painting; from anywhere else it's a real surface in perspective. Off the painting a tiling texture of
// its own (_TileTex) carries on, blended in over the painting's last stretch.
//   _Mode 0 ground (tiles across x / z), 1 wall (tiles across x / y, darker the deeper: _Dark y range), 2 water
//   (ripples, glints, foam around the platform's foot (_Foam: centre x, z, half width, half depth))
Shader "BrawlCircuit/StageGround"
{
    Properties
    {
        _MainTex ("Painting", 2D) = "white" {}
        _TileTex ("Tile", 2D) = "gray" {}
        _NoiseTex ("Noise", 2D) = "gray" {}
        _TileTint ("Tile tint", Color) = (1,1,1,1)
        _TileScale ("Tile size (units)", Float) = 120
        _Eye ("Reference eye", Vector) = (0, 51.6, -230, 0)
        _PlaneZ ("Painting plane z", Float) = 500
        _Rect ("Canvas rect on the plane (x0, y0, x1, y1)", Vector) = (-1100, -400, 1100, 640)
        _Mode ("0 ground, 1 wall, 2 water", Float) = 0
        _Dark ("Wall darkening (y dark, y lit)", Vector) = (-500, -120, 0, 0)
        _Foam ("Foam ellipse (x, z, half w, half d)", Vector) = (0, 0, 210, 48)
        _Wind ("Wind", Float) = 0.6
        _Deep ("Deep water colour", Color) = (0.05, 0.3, 0.38, 1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry-50" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _TileTex, _NoiseTex;
            fixed4 _TileTint, _Deep;
            float _TileScale, _PlaneZ, _Mode, _Wind;
            float4 _Eye, _Rect, _Dark, _Foam;
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; SHADOW_COORDS(1) };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityWorldToClipPos(o.wp);
                TRANSFER_SHADOW(o);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 w = i.wp;
                float t = _Time.y;
                float water = _Mode > 1.5 ? 1 : 0;
                float3 rip = 0;
                if (water > 0)
                {
                    // ripples: a few travelling waves (pushed along by the wind)
                    float a = sin(w.x * 0.045 + w.z * 0.02 - t * (1.1 + _Wind)) + sin(w.x * 0.021 - w.z * 0.05 + t * 0.9) * 0.7
                            + sin((w.x + w.z) * 0.09 - t * 2.3) * 0.35;
                    float b = cos(w.x * 0.033 - w.z * 0.041 + t * 1.3) + cos(w.z * 0.07 + t * 1.7) * 0.5;
                    rip = float3(a, 0, b);
                    w.xz += rip.xz * 1.6;
                }
                // where the reference eye sees this point on the painting
                float k = (_PlaneZ - _Eye.z) / max(w.z - _Eye.z, 1e-3);
                float2 p = _Eye.xy + (w.xy - _Eye.xy) * k;
                float2 uv = (p - _Rect.xy) / (_Rect.zw - _Rect.xy);
                float inside = (w.z > _Eye.z + 1) ? saturate(min(min(uv.x, 1 - uv.x), min(uv.y, 1 - uv.y)) * 14) : 0;
                fixed4 paint = tex2D(_MainTex, saturate(uv));
                float2 tuv = (_Mode > 0.5 && _Mode < 1.5) ? w.xy : w.xz;
                fixed4 tile = tex2D(_TileTex, tuv / _TileScale) * _TileTint;
                if (water > 0)
                {
                    float far = saturate((w.z + 200) / 600);
                    tile = lerp(_Deep * 0.8, _Deep * 1.25, far) + rip.x * 0.025;
                }
                fixed4 c = lerp(tile, paint, inside);
                if (_Mode > 0.5 && _Mode < 1.5) c.rgb *= lerp(0.25, 1, saturate((w.y - _Dark.x) / (_Dark.y - _Dark.x)));
                if (water > 0)
                {
                    // glints and foam
                    float g = tex2D(_NoiseTex, w.xz * 0.012 + float2(t * 0.03, -t * 0.02)).r * tex2D(_NoiseTex, w.xz * 0.027 - float2(t * 0.02, t * 0.04)).r;
                    c.rgb += smoothstep(0.42, 0.6, g) * 0.45;
                    float2 e = (i.wp.xz - _Foam.xy) / _Foam.zw;
                    float d = length(e);
                    float n = tex2D(_NoiseTex, i.wp.xz * 0.03 + t * 0.05).r;
                    float ring = smoothstep(1.32 + n * 0.2, 1.0, d) * (0.55 + 0.45 * sin(d * 38 - t * 3.0 + n * 6));
                    c.rgb = lerp(c.rgb, float3(0.93, 0.98, 1.0), saturate(ring) * 0.8);
                }
                c.rgb *= lerp(0.55, 1, SHADOW_ATTENUATION(i));
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
    Fallback "Legacy Shaders/VertexLit"
}
