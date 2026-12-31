// The menus' plates (Runtime/UI/GameUI.Slab.cs): one quad each, its shape worked out here so every slanted edge is smooth.
// Pass 0: a leaning plate with a three-step gradient down it, a line round it, a glow outside and in, a picture, a glint; its
//         sides can come to a point (an arrow's end, a chevron) and it can be cut to a slanted strip (a ribbon over a corner).
// Pass 1: letters, their colour running down them (the vertices carry it).
Shader "BrawlCircuit/MenuSlab"
{
    Properties { _MainTex ("Picture / font", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Size;   // half width, half height, lean, one screen pixel in these units
            float4 _Shape;  // point (> 0 to the right), taper (both ends pointed), corner length (0: the whole line), how strong the glow inside is
            float4 _Lines;  // line width, glow width, picture (0..1), glint's place across (-9: none)
            float4 _Strip;  // a strip across it: v = x * X + y * Y between Z and W (X = Y = 0: all of it)
            float4 _Uv;     // the picture: uv = p * XY + ZW
            float4 _Top, _Mid, _Low, _Edge, _Glow, _Tint;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            v2f vert (float4 v : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.p = uv; return o; }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.p;
                float hw = _Size.x, hh = _Size.y, px = _Size.w;
                float ay = saturate(abs(p.y) / hh), sy = p.y < 0 ? -1 : 1;
                float x = p.x + _Size.z * p.y - _Shape.x * (0.5 - ay), sx = x < 0 ? -1 : 1;
                float slope = sx * (_Size.z + _Shape.x * sy / hh) + _Shape.y * sy / hh;
                float dx = (abs(x) - hw + _Shape.y * ay) / sqrt(1 + slope * slope), dy = abs(p.y) - hh;
                float d = max(dx, dy), cover = saturate(0.5 - d / px);

                float v = saturate((p.y + hh) / (2 * hh));
                float4 c = v < 0.5 ? lerp(_Top, _Mid, v * 2) : lerp(_Mid, _Low, v * 2 - 1);
                if (_Lines.z > 0) { float4 t = tex2D(_MainTex, p * _Uv.xy + _Uv.zw); float k = t.a * _Lines.z; c = float4(lerp(c.rgb, t.rgb, k), max(c.a, k)); }
                c.rgb = lerp(c.rgb, _Glow.rgb, _Shape.w * exp(d / max(1, _Lines.y * 0.6)));
                if (_Lines.w > -5) { float g = (x + 0.35 * p.y) / (2 * hw) + 0.5 - _Lines.w; c.rgb += 0.42 * c.a * exp(-g * g * 260); }
                c.rgb *= c.a;
                if (_Lines.x > 0)
                {
                    float e = saturate(0.5 + (d + _Lines.x) / px) * _Edge.a;
                    if (_Shape.z > 0) e *= saturate(0.5 + (dx + _Shape.z) / px) * saturate(0.5 + (dy + _Shape.z) / px);
                    c = lerp(c, float4(_Edge.rgb, 1), e);
                }
                if (dot(abs(_Strip.xy), 1) > 0)
                {
                    float s = _Strip.x * x + _Strip.y * p.y, w = length(float2(_Strip.x, _Strip.x * _Size.z + _Strip.y)) * px;
                    cover *= saturate(0.5 + (s - _Strip.z) / w) * saturate(0.5 + (_Strip.w - s) / w);
                }
                c *= cover;
                if (_Glow.a > 0 && _Lines.y > 0)
                {
                    float o = length(max(float2(dx, dy), 0)) / _Lines.y;
                    float g = _Glow.a * exp(-3.2 * o) * saturate(1 - o * 0.55) * (1 - cover);
                    c += float4(_Glow.rgb * g, g);
                }
                return c * float4(_Tint.rgb * _Tint.a, _Tint.a);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (float4 v : POSITION, float4 c : COLOR, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.c = c; o.uv = uv; return o; }
            float4 frag (v2f i) : SV_Target { float a = tex2D(_MainTex, i.uv).a * i.c.a; return float4(i.c.rgb * a, a); }
            ENDCG
        }
    }
}
