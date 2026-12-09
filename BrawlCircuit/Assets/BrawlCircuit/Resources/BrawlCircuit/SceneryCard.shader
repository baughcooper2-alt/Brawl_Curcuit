// A scenery stage's painted distance (SceneryStage): the sky, mountain layers, drifting fog and swaying pines, each a
// flat card, unlit, see-through. Fog (_Scroll: texture widths a second) drifts and breaks up as two copies of itself slide
// past each other at different speeds; a cloud row (_Breakup 0) drifts whole, tiled, so it never pops or resets. A pine (uv2.x: how far its top sways, in units; uv2.y: its phase) bends about its
// root (uv.y 0), more toward its top, with the wind. A card with uv2.x < 0 is a floater instead (a Cromulon's head, a
// planet): it bobs by -uv2.x units, phase uv2.y. _FlowV: lava pouring down (the Lava Room's wall). _MistFade 1: sinks into the mist below _MistY like the 3D set.
// _Twinkle 1: stars, each patch of them brightening and fading at its own pace.
Shader "BrawlCircuit/SceneryCard"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Scroll ("Drift (widths a second)", Float) = 0
        _Breakup ("Fog breaks up as it drifts (0: clouds, keep their shape)", Float) = 1
        _Wind ("Wind", Float) = 0.6
        _Mist ("Mist colour", Color) = (0.94, 0.78, 0.6, 1)
        _MistY ("Mist (start y, full y)", Vector) = (-110, -330, 0, 0)
        _MistFade ("Sinks into the mist", Float) = 0
        _Twinkle ("Twinkle (stars)", Float) = 0
        _FlowV ("Flow down (lava: texture heights a second)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color, _Mist;
            float4 _MistY;
            float _Scroll, _Breakup, _Wind, _MistFade, _Twinkle, _FlowV;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 sway : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float wy : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (v.sway.x < 0)
                {
                    // a floater (a Cromulon's head, a planet): bobbing slowly up and down, drifting a little side to side
                    float t = _Time.y;
                    wp.y += -v.sway.x * sin(t * 0.55 + v.sway.y);
                    wp.x += -v.sway.x * 0.35 * cos(t * 0.31 + v.sway.y * 1.7);
                }
                else if (v.sway.x > 0)
                {
                    float t = _Time.y * (0.7 + _Wind);
                    float h = v.uv.y;
                    float wave = sin(t * 1.3 + v.sway.y) * 0.7 + sin(t * 2.9 + v.sway.y * 1.7) * 0.3;
                    wp.x += v.sway.x * h * h * (0.4 + wave);   // leaning downwind a little, rocking about that
                }
                o.wy = wp.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                o.uv = v.uv;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c;
                if (_FlowV != 0)
                {
                    // lava pouring: two copies sliding down at different speeds and scales, the brighter of them showing,
                    // the whole of it pulsing a little brighter now and then
                    float t = _Time.y * _FlowV;
                    fixed4 a = tex2D(_MainTex, i.uv + float2(0, t));
                    fixed4 b = tex2D(_MainTex, i.uv * float2(0.7, 0.8) + float2(0.37, t * 0.55));
                    c = fixed4(max(a.rgb, b.rgb) * 0.7 + (a.rgb + b.rgb) * 0.2, 1);
                    c.rgb *= 0.92 + 0.08 * sin(_Time.y * 1.3) + 0.05 * sin(_Time.y * 3.7 + i.uv.x * 6);
                }
                else if (_Scroll != 0)
                {
                    float t = _Time.y * _Scroll;
                    c = tex2D(_MainTex, float2(i.uv.x + t, i.uv.y));
                    if (_Breakup > 0) c.a *= lerp(1, saturate(tex2D(_MainTex, float2(i.uv.x * 0.6 - t * 0.7 + 0.3, i.uv.y)).a * 1.6), _Breakup);
                }
                else c = tex2D(_MainTex, i.uv);
                if (_Twinkle > 0)
                {
                    // each little patch of sky its own pace and phase: stars brighten and fade
                    float h = frac(sin(dot(floor(i.uv * 220), float2(12.9898, 78.233))) * 43758.5453);
                    float tw = 0.3 + 0.7 * (0.5 + 0.5 * sin(_Time.y * (0.8 + h * 2.6) + h * 40));
                    c.a *= lerp(1, tw, _Twinkle);
                }
                c *= _Color;
                float mist = pow(saturate((_MistY.x - i.wy) / max(1, _MistY.x - _MistY.y)), 1.2) * _MistFade;
                c.rgb = lerp(c.rgb, _Mist.rgb, mist);
                clip(c.a - 0.004);
                return c;
            }
            ENDCG
        }
    }
}
