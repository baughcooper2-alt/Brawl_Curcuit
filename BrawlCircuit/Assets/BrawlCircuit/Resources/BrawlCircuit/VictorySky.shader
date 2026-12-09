// The results screen's victory stage, its sky (ResultsStage.cs): a sunset, as on Smash 4's victory screen. Deep violet
// overhead through magenta into a warm peach at the horizon, a low glow where the sun has just gone down behind the
// winner, and long thin clouds lit pink and gold from below drifting slowly across. Drawn on a quad that rides with the
// winners' camera far out in front of it; the colour comes from the direction looked along (the horizon is where it is
// in the world, whatever the camera does), so the grid floor (VictoryGrid.shader) meets it at its haze.
Shader "BrawlCircuit/VictorySky"
{
    Properties
    {
        _Top ("Overhead", Color) = (0.20, 0.13, 0.42, 1)
        _Mid ("Middle", Color) = (0.78, 0.36, 0.62, 1)
        _Low ("Low", Color) = (1.00, 0.62, 0.52, 1)
        _Haze ("Horizon haze", Color) = (1.00, 0.78, 0.70, 1)
        _Accent ("Winner's colour", Color) = (0.2, 0.75, 1, 1)
        _T ("Seconds", Float) = 0
        _Flare ("The call's flare", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Top, _Mid, _Low, _Haze, _Accent;
            float _T, _Flare;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm (float2 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 4; k++) { s += a * noise(p); p *= 2.03; a *= 0.5; }
                return s;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.world - _WorldSpaceCameraPos);
                float e = d.y;                                   // how high up (0: the horizon)
                float az = atan2(d.x, d.z);                      // round the horizon (0: straight ahead, behind the winner)
                // the gradient: haze at the horizon, peach, magenta, violet overhead
                float t = saturate(e / 0.42);
                float3 c = lerp(_Haze.rgb, _Low.rgb, smoothstep(0.0, 0.12, t));
                c = lerp(c, _Mid.rgb, smoothstep(0.12, 0.55, t));
                c = lerp(c, _Top.rgb, smoothstep(0.5, 1.0, t));
                c = lerp(c, lerp(c, _Accent.rgb, 0.5), 0.12 * smoothstep(0.3, 1, t)); // (a touch of the winner's colour up high)
                // the afterglow of the sun, low and straight ahead
                float glow = exp(-az * az * 3.0) * exp(-max(e, 0) * 9.0);
                c += float3(1.0, 0.72, 0.45) * glow * (0.35 + 0.25 * _Flare);
                // long thin clouds, stretched along the horizon, lit from below (gold near the horizon, pink higher)
                float band = smoothstep(0.015, 0.06, e) * (1 - smoothstep(0.26, 0.42, e));
                float2 q = float2(az * 2.2 + _T * 0.004, e * 22.0);
                float n = fbm(q * float2(1.0, 1.0)) * 0.65 + fbm(q * float2(3.1, 2.0) + 7.3) * 0.35;
                float cloud = smoothstep(0.52, 0.72, n) * band;
                float under = smoothstep(0.55, 0.9, fbm(q + float2(0, -0.35)));          // their undersides, catching the light
                float3 lit = lerp(float3(1.0, 0.82, 0.55), float3(1.0, 0.62, 0.78), smoothstep(0.05, 0.3, e));
                float3 shade = lerp(_Mid.rgb, _Top.rgb, 0.45) * 0.85;
                c = lerp(c, lerp(shade, lit, 0.35 + 0.65 * under), cloud * 0.85);
                // below the horizon (hidden by the floor): the haze
                c = lerp(c, _Haze.rgb, smoothstep(0.0, -0.02, e));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
