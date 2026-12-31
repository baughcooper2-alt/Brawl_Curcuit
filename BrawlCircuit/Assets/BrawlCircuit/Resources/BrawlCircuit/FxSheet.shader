// One frame of a sprite-sheet effect (ui/kit/fx: hit sparks, dust, rings, the KO blast; EffectsView.Sheets.cs): the cell
// _Frame.z of a _Frame.x by _Frame.y grid (row-major from the top left), tinted by _Color, faded by _Color.a.
// _Additive 1 adds it as light, 0 lays it over with its alpha (one premultiplied blend does both).
Shader "BrawlCircuit/FxSheet"
{
    Properties
    {
        _MainTex ("Sheet", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Frame ("Columns, rows, frame", Vector) = (4, 4, 0, 0)
        _Additive ("Additive", Float) = 1
        _Mono ("In the tint alone (the sheet only says how bright)", Float) = 0
        _Pre ("Its colours are already times its alpha (a camera's picture)", Float) = 0
        _ZTest ("Depth test (the KO layer's: Always)", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [_ZTest]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            float4 _Frame;
            float _Additive, _Mono, _Pre;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float cols = max(1, _Frame.x), rows = max(1, _Frame.y), f = floor(_Frame.z);
                float col = fmod(f, cols), row = floor(f / cols);
                o.uv = float2((col + v.uv.x) / cols, 1 - (row + 1 - v.uv.y) / rows);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                c.rgb = lerp(c.rgb, max(c.r, max(c.g, c.b)), _Mono);
                c *= _Color;
                c.rgb *= lerp(c.a, _Color.a, _Pre);
                c.a *= 1 - _Additive;
                return c;
            }
            ENDCG
        }
    }
}
