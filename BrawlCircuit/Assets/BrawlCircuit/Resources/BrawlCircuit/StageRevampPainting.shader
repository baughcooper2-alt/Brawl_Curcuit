Shader "BrawlCircuit/StageRevampPainting"
{
    Properties
    {
        _MainTex("Painting",2D)="white"{}
        _MaskTex("R foliage G light B water",2D)="black"{}
        _Mode("0 painting 1 fog 2 rain",Float)=0
        _Color("Tint",Color)=(1,1,1,1)
        _Cold("Cold lighting",Float)=0
        _Wind("Wind strength",Float)=0
        _BottomFade("Bottom scenery edge fade",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_MaskTex;float _Mode,_Cold,_Wind,_BottomFade;fixed4 _Color;
            struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
            float hash(float n){return frac(sin(n*127.1)*43758.5453);}
            fixed4 frag(v2f i):SV_Target
            {
                float t=_Time.y;float2 uv=i.uv;
                if(_Mode>1.5)
                {
                    float x=uv.x+uv.y*.035;float lane=floor(x*210);float seed=hash(lane);
                    float streak=step(.975,frac(x*210))*step(.90,frac(uv.y*(8+seed*6)+t*(.7+seed*.7)+seed*31));
                    float fade=saturate(uv.y*8)*saturate((1-uv.y)*6);return fixed4(.57,.75,.91,streak*fade*.23);
                }
                if(_Mode>.5)
                {
                    float n=.5+.25*sin(uv.x*15-t*.055+sin(uv.x*4+t*.04))+.25*sin(uv.x*24+t*.07);
                    float a=pow(saturate(sin(uv.y*3.14159265)),2)*n*.11;
                    return lerp(fixed4(.77,.69,.48,a),fixed4(.20,.42,.59,a),_Cold);
                }
                fixed4 mask=tex2D(_MaskTex,uv);float gust=.6+.4*sin(t*.48+sin(t*.19));
                float2 displaced=uv;displaced.x+=mask.r*_Wind*.0015*sin(uv.y*34+t*1.1)*gust;
                // Move the fountain's painted streaks, not the stone statue or architecture.
                displaced.y+=mask.b*.0025*sin(uv.y*85+t*5.0);displaced.x+=mask.b*.0008*sin(uv.y*71-t*2.0);
                fixed4 c=tex2D(_MainTex,displaced);float pulse=.7+.15*sin(t*.85+uv.x*19)+.15*sin(t*1.4+uv.y*13);
                c.rgb+=mask.g*float3(.035,.043,.054)*pulse;
                c.rgb+=mask.b*.015*sin(uv.y*100+t*6.0);c.a*=lerp(1,smoothstep(0,.13,uv.y),_BottomFade);return c*_Color;
            }
            ENDCG
        }
    }
}
