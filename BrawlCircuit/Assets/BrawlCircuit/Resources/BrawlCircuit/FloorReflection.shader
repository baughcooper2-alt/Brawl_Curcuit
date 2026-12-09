// The fighters' reflection on a glossy floor (FloorReflection.cs): the mirrored camera's picture (_ReflTex, alpha where a
// fighter is), read at this pixel's place on screen, laid over the floor at _Amount, fading toward the floor's front and
// back and its ends, a little softened. Lives in Resources so Shader.Find works in builds.
Shader "BrawlCircuit/FloorReflection"
{
    Properties
    {
        _ReflTex ("Reflection", 2D) = "black" {}
        _Amount ("Amount", Float) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _ReflTex; float4 _ReflTex_TexelSize;
            float _Amount;
            struct v2f { float4 pos : SV_POSITION; float4 sp : TEXCOORD0; float2 uv : TEXCOORD1; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.sp = ComputeScreenPos(o.pos);
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 s = i.sp.xy / i.sp.w;
                float2 t = _ReflTex_TexelSize.xy * 1.5;
                // a 5-tap soften (a polished floor, not a mirror)
                float4 r = tex2D(_ReflTex, s) * 0.4 + (tex2D(_ReflTex, s + float2(t.x, 0)) + tex2D(_ReflTex, s - float2(t.x, 0))
                         + tex2D(_ReflTex, s + float2(0, t.y)) + tex2D(_ReflTex, s - float2(0, t.y))) * 0.15;
                // fading toward the sheet's ends (x) and its front and back (y: the lane is its middle)
                float edge = smoothstep(0, 0.06, i.uv.x) * smoothstep(1, 0.94, i.uv.x);
                float lane = 1 - smoothstep(0.15, 0.5, abs(i.uv.y - 0.5));
                return fixed4(r.rgb, r.a * _Amount * edge * lane);
            }
            ENDCG
        }
    }
    Fallback Off
}
