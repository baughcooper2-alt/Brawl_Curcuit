// Brawl Circuit live fire on a model (Built-in Render Pipeline): a fighter's "fire_" material (Heatblast's flame hair:
// tools/fighters/split_fire.py) drawn as burning flame instead of a lit surface. Both sides, glowing (added to what's
// behind), the flame tips licking about (vertices swayed more the higher they are over _Base, in the model's own units),
// its colour flickering from hot yellow at the roots to orange at the tips. FighterView.FireParts makes these; _Seed keeps
// two fighters' flames out of step. Lives in Resources so Shader.Find works in builds.
Shader "BrawlCircuit/Fire"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Hot ("Hot (roots)", Color) = (1, 0.93, 0.5, 1)
        _Warm ("Warm (tips)", Color) = (1, 0.42, 0.06, 1)
        _Base ("Flame base height (model units)", Float) = 1.5
        _Span ("Flame height (model units)", Float) = 0.5
        _Wobble ("Sway (model units)", Float) = 0.065
        _Seed ("Seed", Float) = 0
        _Dim ("Dim", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Hot, _Warm;
            float _Base, _Span, _Wobble, _Seed, _Dim;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float h : TEXCOORD1; float3 op : TEXCOORD2; };

            v2f vert (appdata_base v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                float h = saturate((p.y - _Base) / max(_Span, 0.001));
                float t = _Time.y * 7.0 + _Seed;
                float k = _Wobble * h * h;
                p.x += sin(t + p.y * 9.0 + p.z * 3.0) * k;
                p.z += cos(t * 1.3 + p.y * 7.0 + p.x * 4.0) * k;
                p.y += (sin(t * 1.7 + p.x * 11.0) * 0.5 + 0.5) * k * 0.7;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.uv = v.texcoord.xy;
                o.h = h;
                o.op = p;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y * 9.0 + _Seed;
                float n = (sin(t + i.op.y * 23.0 - i.op.x * 7.0) * 0.5 + 0.5) * 0.6
                        + (sin(t * 2.3 + i.op.y * 41.0 + i.op.z * 13.0) * 0.5 + 0.5) * 0.4;
                fixed3 c = lerp(_Warm.rgb, _Hot.rgb, saturate(1.0 - i.h * 0.85 + (n - 0.5) * 0.6));
                fixed3 tex = tex2D(_MainTex, i.uv).rgb;
                c *= 0.65 + 0.55 * dot(tex, fixed3(0.333, 0.333, 0.333));
                float flick = 0.85 + 0.15 * sin(_Time.y * 23.0 + _Seed * 3.0);
                float a = saturate((0.95 - i.h * 0.4 + (n - 0.5) * 0.35) * flick);
                return fixed4(c * 1.35 * _Dim, a);
            }
            ENDCG
        }
    }
}
