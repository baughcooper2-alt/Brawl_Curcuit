// A living stage's little moving things (LivingStage): leaves, sand grains, spray, wind lines, birds, drifting clouds,
// all quads in a batch (vertex colour tints and fades them), and Gaara's painted cut-out (_Form < 1: still sand, eaten
// away with noise from the feet up, a sandy rim on the edge; _Sway flutters his coat's hem in the wind).
Shader "BrawlCircuit/StageSprite"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _NoiseTex ("Noise", 2D) = "gray" {}
        _Form ("Formed (0..1)", Float) = 1
        _Rim ("Forming rim colour", Color) = (0.95, 0.78, 0.45, 1)
        _Sway ("Hem flutter (uv)", Float) = 0
        _Wind ("Wind", Float) = 0.6
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha [_DstBlend]
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _NoiseTex;
            float4 _MainTex_ST;
            fixed4 _Rim;
            float _Form, _Sway, _Wind;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.col = v.color;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y;
                // the coat's hem flutters (a band round the bottom of the coat; the feet stay put, the body above too)
                float hem = smoothstep(0.1, 0.24, uv.y) * (1 - smoothstep(0.24, 0.46, uv.y));
                uv.x += _Sway * hem * (sin(t * 5.3 + uv.y * 40.0) * 0.7 + sin(t * 8.1 + uv.y * 23.0) * 0.3) * (0.5 + _Wind);
                fixed4 c = tex2D(_MainTex, uv) * i.col;
                if (_Form < 0.999)
                {
                    float n = tex2D(_NoiseTex, i.uv * 3.0).r;
                    float edge = _Form * 1.15 - i.uv.y + (n - 0.5) * 0.2;
                    clip(edge);
                    c.rgb = lerp(c.rgb, _Rim.rgb, saturate(1 - edge / 0.06));
                }
                clip(c.a - 0.01);
                return c;
            }
            ENDCG
        }
    }
}
