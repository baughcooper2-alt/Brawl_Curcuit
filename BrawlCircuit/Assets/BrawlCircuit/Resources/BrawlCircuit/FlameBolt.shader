// A fiery shot in Cuphead's style (ProjectilesView: his peashooter's shot, his EX "mega" shot): a rounded head at the front
// and flame tongues streaming back from it to a point, flickering, white inside (whiter toward the head) turning to _Body
// and _Edge at its rim; _Lines draws faint wiggly _Edge lines inside the white (the mega shot's). Drawn on a quad along its
// flight: p.x -1 (the tail) to 1 (the front), p.y -1..1 across. _HeadX / _HeadRX: where the head's middle sits and how
// long it is (in p.x); _T: time (frames), _Seed: its tongues.
Shader "BrawlCircuit/FlameBolt"
{
    Properties
    {
        _HeadX ("Head middle", Float) = 0.55
        _HeadRX ("Head length", Float) = 0.4
        _Core ("Core", Color) = (1,1,1,1)
        _Body ("Body", Color) = (0.35,0.85,1,1)
        _Edge ("Edge", Color) = (0.05,0.6,0.95,1)
        _Lines ("Inner lines", Range(0,1)) = 0
        _T ("Time", Float) = 0
        _Seed ("Seed", Float) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Core, _Body, _Edge;
            float _HeadX, _HeadRX, _Lines, _T, _Seed, _Alpha;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // CORE BEGIN
            float Hash1(float n) { return frac(sin(n * 127.1) * 43758.5453); }

            float Noise1(float x)
            {
                float i = floor(x);
                float f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(Hash1(i), Hash1(i + 1.0), f);
            }

            float4 Bolt(float2 p)
            {
                float x = p.x;
                float ay = abs(p.y);
                float side = p.y > 0.0 ? 1.0 : -1.0;
                // the head: an ellipse at the front
                float hx = (x - _HeadX) / _HeadRX;
                float head = 1.0 - sqrt(hx * hx + (p.y / 0.86) * (p.y / 0.86));
                // the tail: from the head back to a point, its edges broken into tongues streaming back
                float u = saturate((x + 1.0) / (_HeadX + 1.0)); // 0 at the tail's end, 1 at the head
                float tph = frac(x * 3.2 + _T * 0.35 + side * 0.37 + Hash1(_Seed) * 3.0);
                float tongue = pow(1.0 - abs(tph * 2.0 - 1.0), 2.2); // smooth licks with sharp tips between
                float tw = 0.74 + 0.36 * tongue + 0.12 * (Noise1(x * 7.0 + _T * 0.6 + side * 11.0 + _Seed) - 0.5);
                float w = pow(u, 0.75) * tw * 0.82;
                float tail = lerp(-9.0, w - ay, step(x, _HeadX));
                float ins = max(head * 0.9, tail);
                float aa = max(fwidth(ins) * 1.1, 0.01);
                float shape = smoothstep(-aa, aa, ins);
                // how far out from the middle (0) to the rim (1)
                float wr = head * 0.9 >= tail ? saturate(1.0 - head) : saturate(ay / max(w, 0.02)); // (whichever part this is)
                float frontK = saturate((x + 0.4) / (_HeadX + 0.4));
                float coreK = (1.0 - smoothstep(0.35, 0.7, wr)) * (0.45 + 0.55 * frontK);
                float3 c = lerp(_Body.rgb, _Edge.rgb, smoothstep(0.72, 1.0, wr));
                c = lerp(c, _Core.rgb, saturate(coreK * 1.6));
                // the mega shot's wiggly lines inside the white
                float wig = sin(p.y * 9.0 + Noise1(x * 5.0 + _T * 0.4 + _Seed) * 6.0 + _T * 0.2);
                float lines = (1.0 - smoothstep(0.0, 0.12, abs(wig))) * _Lines * coreK;
                c = lerp(c, _Body.rgb, lines * 0.7);
                float glow = exp(-max(-ins, 0.0) / 0.12) * (1.0 - shape) * 0.45;
                float3 rgb = c * shape + _Body.rgb * glow;
                float a = saturate(shape + glow * 0.5);
                return float4(rgb, a) * _Alpha;
            }
            // CORE END

            fixed4 frag (v2f i) : SV_Target
            {
                return Bolt(i.uv * 2.0 - 1.0);
            }
            ENDCG
        }
    }
}
