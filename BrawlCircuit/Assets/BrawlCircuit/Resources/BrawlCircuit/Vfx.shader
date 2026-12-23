// The fight's flashes, rings, swipes, sparks, bolts and jets (EffectsView.Fancy.cs), each drawn inside one flat card: hot
// white at the heart, the effect's own colour through the body, a deep shade of it at the rim that darkens what's behind
// (so it reads on a bright stage as well as a dark one), torn by moving noise and eaten away as it ages instead of fading.
// The card's object-space x, y are the shape's own coordinates. Premultiplied: colour adds, alpha covers.
Shader "BrawlCircuit/Vfx"
{
    Properties
    {
        _Color ("Colour (alpha: how strong)", Color) = (1,1,1,1)
        _Tint ("Tint", Color) = (1,1,1,1)      // an effect preset's dressing, as in Unlit.shader
        _Whiten ("Whiten", Float) = 0
        _Kind ("Kind", Float) = 0
        _P ("Shape (half angle, thickness, -, -)", Vector) = (0,0,0,0)
        _Age ("Age 0..1", Float) = 0
        _Seed ("Seed", Float) = 0
        _Cover ("How much it covers", Float) = 0.5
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
            float4 _Color, _Tint, _P;
            float _Whiten, _Kind, _Age, _Seed, _Cover;

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.p = v.xy; return o; }

            float hash (float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float noise (float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm (float2 p) { return noise(p) * 0.55 + noise(p * 2.13 + 5.2) * 0.3 + noise(p * 4.31 + 1.7) * 0.15; }

            // heat 0..1.3 -> the colour: a deep rim, the body, a pale band, white-hot
            float3 Ramp (float3 c, float h)
            {
                float3 deep = c * c * 0.42 + c * 0.06;
                float3 pale = lerp(c, 1, 0.42);
                float3 o = lerp(deep, c, smoothstep(0.02, 0.38, h));
                o = lerp(o, pale, smoothstep(0.55, 0.92, h));
                return lerp(o, 1, smoothstep(0.95, 1.2, h) * 0.9);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                int kind = (int)round(_Kind);
                float2 p = i.p;
                float t = saturate(_Age), s = _Seed;
                float r = length(p), ang = atan2(p.y, p.x);
                float heat = 0, a = 0; // how hot, how solid
                float glow = 0;        // soft light round it (only adds)

                if (kind == 1 || kind == 2) // a shock ring; a swipe (a crescent centred on +x)
                {
                    float th = max(_P.y, 0.02), edge = 1;
                    float along = ang * 2.2;
                    if (kind == 2)
                    {
                        float u = ang / max(_P.x, 0.05);
                        if (abs(u) >= 1.12) return 0;
                        edge = sqrt(saturate(1 - u * u));
                        th *= edge;
                        th = max(th, 0.004);
                    }
                    else along = 0;
                    // (the noise runs round the circle without a seam)
                    float2 q = float2(cos(ang), sin(ang));
                    float streak = kind == 2 ? fbm(float2(r * 26 + s * 9, along - t * 2 + s)) : fbm(q * 5.5 + s * 7 + r * 1.5);
                    float tear = fbm(q * 3.2 + float2(s * 13, r * 5 - t * 1.4));
                    float th2 = th * (0.75 + 0.6 * tear) * 1.35;
                    float x = (r - (1 - th2)) / th2;                    // 0 the inner side .. 1 the front
                    float aa = max(fwidth(r), 1e-4);
                    float front = saturate((1 - r) / aa * 0.5);
                    float body = saturate(x) * front;
                    float left = body * (0.55 + 0.75 * streak) - t * t * 1.05 - (1 - edge) * 0.25;
                    a = smoothstep(0, 0.14, left) * front;
                    heat = a * (0.25 + 1.05 * pow(saturate(x), 2.2) * (1 - t * 0.75) + 0.25 * (streak - 0.5));
                    glow = exp(-abs(r - 1 + th * 0.35) * 9) * 0.35 * (1 - t) * edge;
                }
                else if (kind == 3) // a spike of light: x 0 its base .. 1 its tip, 1 wide at the base
                {
                    float w = 0.5 * pow(saturate(1 - p.x), 0.75) * smoothstep(-0.08, 0.06, p.x);
                    float d = abs(p.y) / max(w, 1e-3);
                    a = smoothstep(1, 0.62, d) * step(1e-3, w);
                    heat = a * (1.15 - 0.75 * d - 0.35 * p.x - 0.3 * t);
                    glow = exp(-d * 1.5) * 0.25 * step(1e-3, w);
                }
                else if (kind == 4) // a four-pointed star with a round hot heart
                {
                    float2 q = abs(p);
                    float k = pow(pow(q.x, 0.52) + pow(q.y, 0.52), 1 / 0.52);
                    float star = 1 - k;
                    float heart = 1 - r / 0.34;
                    float m = max(star, heart * 0.9);
                    a = smoothstep(0, 0.1, m);
                    heat = a * (0.4 + 1.3 * saturate(m));
                    glow = pow(saturate(1 - r), 3) * 0.5;
                }
                else if (kind == 5) // the contact flash: a white-hot ragged burst
                {
                    float2 q = float2(cos(ang), sin(ang));
                    float spikes = noise(q * 4.3 + s * 11) * 0.6 + noise(q * 9.1 + s * 5) * 0.4;
                    float rim = 0.55 + 0.62 * spikes;
                    float m = 1 - r / rim;
                    a = smoothstep(0, 0.12, m - t * 0.35);
                    heat = a * (0.5 + 1.8 * saturate(m));
                    glow = pow(saturate(1 - r / 1.45), 2) * 0.6;
                }
                else if (kind == 6) // a glow: bright in the middle, faint uneven rays, no edge
                {
                    float2 q = float2(cos(ang), sin(ang));
                    float rays = 0.72 + 0.56 * noise(q * 3.7 + s * 9);
                    float f = saturate(1 - r);
                    glow = (f * f * 0.9 * lerp(1, rays, smoothstep(0.1, 0.6, r)) + pow(f, 7) * 0.9);
                }
                else if (kind == 7) // a ball of light, 1 across
                {
                    float m = 1 - r * 2;
                    a = smoothstep(0, 0.25, m);
                    heat = a * (0.35 + 1.1 * saturate(m));
                    glow = pow(saturate(1 - r / 0.85), 2) * 0.6;
                }
                else if (kind == 8) // a soft cloud of its colour, 1 across, torn up as it goes
                {
                    float n = fbm(p * 3.4 + s * 17 + float2(0, -t * 0.7));
                    float m = (1 - r * 2) * 1.2 + (n - 0.5) * 0.9 - t * 0.45;
                    a = smoothstep(0, 0.4, m) * 0.95;
                    float lit = saturate(0.45 + p.y * 0.9 - p.x * 0.4 + (n - 0.5) * 1.1);
                    float3 c8 = lerp(_Color.rgb * 0.62, lerp(_Color.rgb, 1, 0.3), lit);
                    a *= saturate(_Color.a) * _Tint.a;
                    c8 = lerp(c8 * _Tint.rgb, 1, _Whiten);
                    return float4(c8 * a, a);
                }
                else if (kind == 9) // a bar of light, 1 long (x or y, whichever way it's stretched) and 1 thick
                {
                    if (_P.y > 0.5) p = p.yx;
                    float d = abs(p.y) * 2, ends = saturate((0.5 - abs(p.x)) * _P.x + 0.5);
                    a = smoothstep(1.1, 0.7, d) * ends;
                    heat = a * (1.2 - 0.75 * d);
                    glow = exp(-d * 1.25) * 0.4 * ends * saturate(1.5 - d * 0.5);
                }
                else if (kind == 10) // a jet of fire or exhaust: x 0 the nozzle .. 1 the end, y -0.5..0.5
                {
                    float x = p.x, flow = _P.w;
                    float n = fbm(float2(x * 3.2 - flow * 2.6 + s * 7, p.y * 4.5 + s * 3));
                    float wob = (noise(float2(x * 2.5 - flow * 2 + s, s * 5)) - 0.5) * 0.35 * x;
                    float w = (0.16 + _P.x * sqrt(saturate(x))) * smoothstep(-0.05, 0.05, x) * (1 - 0.35 * x);
                    float d = abs(p.y - wob) / max(w, 1e-3);
                    float left = (1 - d * d) * (1.15 - x * 0.75) + (n - 0.5) * (0.35 + 1.5 * x) - x * 0.32 - t * t * 1.1;
                    a = smoothstep(0, 0.16, left);
                    heat = a * saturate(left * 1.25 + 0.18 - 0.35 * x);
                    glow = exp(-d * d * 0.9) * (1 - x) * 0.4 * (1 - t) * smoothstep(-0.12, 0.05, x) * step(x, 1);
                }
                else if (kind == 11) // an impact's ball of fire or force, radius 1: bursts, then is eaten from the middle out
                {
                    float2 flow = p / max(r, 0.05) * (t * 0.9);
                    float n = fbm(p * 2.6 - flow * 1.6 + s * 19);
                    float2 q = float2(cos(ang), sin(ang));
                    float lobes = noise(q * 2.6 + s * 7) * 0.7 + noise(q * 6 + s * 3) * 0.3;
                    float rim = 0.62 + 0.42 * lobes;
                    float hole = saturate(t * 1.5 - 0.35);
                    float left = min((rim - r) * 3.2, 1) + (n - 0.55) * 1.1 - hole * (1.45 - r * 0.8);
                    a = smoothstep(0, 0.12, left);
                    heat = a * saturate(1.25 - r * 0.85 - t * 1.05 + (n - 0.5) * 0.9 + saturate(left) * 0.2);
                    glow = pow(saturate(1 - r / 1.35), 2) * 0.55 * (1 - t);
                }
                else if (kind == 12) // lightning along x 0..1, y -0.5..0.5, redrawn a few times a second
                {
                    float k = s * 31 + floor(_P.w * 12) * 7.7;
                    float x = p.x, pin = saturate(x * 5) * saturate((1 - x) * 6);
                    float y1 = ((noise(float2(x * 6 + k, 1)) - 0.5) * 0.7 + (noise(float2(x * 17 + k, 4)) - 0.5) * 0.3) * pin;
                    float y2 = ((noise(float2(x * 5 + k, 9)) - 0.5) * 0.95 + (noise(float2(x * 21 + k, 7)) - 0.5) * 0.35) * pin;
                    float th = _P.y * (1 - 0.75 * t) * (1 - 0.5 * x);
                    float inside = step(0, x) * step(x, 1);
                    float d1 = abs(p.y - y1) / max(th, 1e-3), d2 = abs(p.y - y2) / max(th * 0.55, 1e-3);
                    a = max(smoothstep(1.2, 0.7, d1), smoothstep(1.2, 0.7, d2) * step(x, 0.8)) * inside;
                    heat = a * (1.25 - 0.55 * min(d1, d2));
                    glow = (exp(-d1 * 0.42) * 0.5 + exp(-d2 * 0.5) * 0.2) * inside;
                }
                else // 13: a column of energy, y 0 the floor .. 1 the top, x -0.5..0.5
                {
                    float y = p.y, flow = _P.w;
                    float n = fbm(float2(p.x * 7 + s * 5, y * 2.4 - flow * 3.2 + s));
                    float w = 0.3 * (1 - 0.45 * y) * (1 + 0.5 * exp(-y * 9)) * (1 - t * t * 0.7);
                    float d = abs(p.x) / max(w, 1e-3);
                    float left = (1 - d * d) + (n - 0.5) * (0.7 + 0.9 * y) - y * y * 0.55 - t * t * 1.1;
                    a = smoothstep(0, 0.16, left) * step(-0.02, y);
                    heat = a * saturate(left * 0.95 + 0.2 - 0.25 * y);
                    glow = exp(-d * d * 0.6) * (1 - saturate(y)) * 0.4 * (1 - t) * step(-0.02, y);
                }

                float str = saturate(_Color.a) * _Tint.a;
                float3 col = Ramp(_Color.rgb, heat);
                // (its strength: solid until it's nearly gone, so a piece is eaten away more than it fades)
                float solid = a * saturate(str * 1.6);
                float3 rgb = col * solid + _Color.rgb * glow * str * 0.6;
                rgb = lerp(rgb * _Tint.rgb, solid + glow * str, _Whiten);
                // (it covers most of what's under it: pieces laid over each other keep their colours instead of adding up to white)
                return float4(rgb, solid * lerp(0.6, 1, _Cover));
            }
            ENDCG
        }
    }
}
