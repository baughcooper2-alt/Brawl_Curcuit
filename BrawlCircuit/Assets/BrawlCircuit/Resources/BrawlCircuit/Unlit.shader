// Flat colour for effects, shield bubbles, rings (alpha or additive blending).
Shader "BrawlCircuit/Unlit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        // An effect preset's dressing on top of _Color (EffectsView: AttackEffectProfile opacity / glow / brightness):
        // _Tint multiplies it, _Whiten mixes it toward white. Defaults leave it as it is.
        _Tint ("Tint", Color) = (1,1,1,1)
        _Whiten ("Whiten", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
        // Always (8) draws over everything (the KO blast); default LessEqual.
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Z Test", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        ZTest [_ZTest]
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float4 _Tint;
            float _Whiten;
            float4 vert (float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            fixed4 frag (float4 pos : SV_POSITION) : SV_Target
            {
                float4 c = _Color * _Tint;
                c.rgb = lerp(c.rgb, 1, _Whiten);
                return fixed4(c.rgb, saturate(c.a));
            }
            ENDCG
        }
    }
}
