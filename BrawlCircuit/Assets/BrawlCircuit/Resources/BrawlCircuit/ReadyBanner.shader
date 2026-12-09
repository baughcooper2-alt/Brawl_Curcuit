// The fighter select's READY TO FIGHT! banner (GameUI.Ready.cs draws it straight with GL, in the UI's 720-tall units).
// Pass 0, the banner: a quad over the lower part of the screen, its uv the UI position. A red banner with a black one
// behind it and a soft shadow, shorter on the left and taller on the right, jagged top and bottom edges with sharp
// notches, the ends cut on a slant; red-and-black streaks crawling along it, slanted speed lines, a hot rim along its
// top. While it moves, red motion streaks round it; as the match starts, a blue streak bursting in from the left edge
// behind it. Pass 1, the letters: the font's glyphs as quads (the font texture's alpha), in their vertex colour (the
// shadow and black outline) or, for the face, silvery white with a white glint running across.
Shader "BrawlCircuit/ReadyBanner"
{
    Properties
    {
        _MainTex ("Font texture (pass 1)", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha // (premultiplied)
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Geo;    // the banner at rest: its centre line's y at the screen's left and right edges, its half height there
            float4 _Size;   // the screen's width and height (UI units), the banner's left and right ends (along it)
            float4 _Anim;   // its shift from rest (x, y), how hard it's moving (the motion streaks), the blue streak (0..1)
            float _T;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            // How deep the edge is cut in at x (in half heights): every other notch or so a saw tooth (sloping in, then
            // a sheer step) or a V.
            float Notch(float x, float seed)
            {
                float s = x / 58.0;
                float i = floor(s);
                float f = frac(s);
                float depth = step(0.5, hash11(i * 1.31 + seed)) * (0.05 + 0.16 * hash11(i * 2.7 + seed));
                return depth * lerp(f, 1.0 - abs(f * 2.0 - 1.0), step(0.5, hash11(i * 0.77 + seed * 3.0)));
            }

            // How far inside a banner of half height hh (centre line yc) the point (x, y) is, UI units (< 0: outside).
            float Inside(float x, float y, float yc, float hh, float xa, float xb, float seed)
            {
                float dy = y - yc;
                float top = dy + hh - Notch(x, seed) * hh;
                float bottom = hh - Notch(x + 500.0, seed + 9.0) * hh - dy;
                float right = xb - dy * 0.45 - x;        // the ends cut on a slant, leaning like the letters
                float left = x - (xa - dy * 0.45);
                return min(min(top, bottom), min(right, left));
            }

            float4 Over(float4 back, float4 front) { return front + back * (1.0 - front.a); }

            float4 Banner(float2 P) // P: UI units, y down
            {
                float px = max(fwidth(P.x), 0.0001);
                float W = _Size.x;

                // the banner, where it is now
                float X = P.x - _Anim.x;
                float Y = P.y - _Anim.y;
                float yc = lerp(_Geo.x, _Geo.y, X / W);
                float hh = max(10.0, lerp(_Geo.z, _Geo.w, X / W));
                float dy = Y - yc;
                float v = dy / hh;                         // -1 at the top edge, 1 at the bottom

                // a soft shadow, down and to the right
                float shadow = saturate(Inside(X - 12.0, Y - 16.0, yc, hh * 1.18 + 6.0, _Size.z - 30.0, _Size.w + 20.0, 4.0) / 16.0 + 0.3);
                float4 o = float4(0.0, 0.0, 0.0, shadow * 0.5);

                // the black banner behind, bigger, up and to the left
                float inB = Inside(X + 10.0, Y + 5.0, yc, hh * 1.18 + 6.0, _Size.z - 30.0, _Size.w + 20.0, 4.0);
                float aB = saturate(inB / px + 0.5);
                float bl = hash11(floor((Y - yc) / 6.0) * 3.7 + 1.0);
                float bs = frac(X / (160.0 + 240.0 * bl) + bl * 11.0 + _T * 0.05 * (1.0 + bl));
                float bline = step(frac((Y - yc) / 6.0), 0.3) * step(0.55, bl) * step(bs, 0.35);
                float3 black = lerp(float3(0.03, 0.0, 0.01), float3(0.45, 0.02, 0.05), bline);
                o = Over(o, float4(black * aB, aB));

                // the red banner
                float inR = Inside(X, Y, yc, hh, _Size.z, _Size.w, 1.0);
                float aR = saturate(inR / px + 0.5);
                float3 red = lerp(float3(1.0, 0.24, 0.2), float3(0.86, 0.03, 0.08), smoothstep(-0.95, -0.15, v));
                red = lerp(red, float3(0.34, 0.0, 0.04), smoothstep(0.15, 1.0, v));
                // red-and-black streaks crawling along it
                float lanes = (v + 1.0) * 7.0;
                float lh = hash11(floor(lanes) * 4.1 + 2.0);
                float lf = frac(lanes);
                float sx = frac(X / (180.0 + 260.0 * lh) + lh * 13.0 + _T * 0.08 * (1.0 + lh));
                float dark = step(0.45, lh) * smoothstep(0.0, 0.05, sx) * (1.0 - smoothstep(0.3 + 0.3 * lh, 0.4 + 0.3 * lh, sx));
                dark *= smoothstep(0.08, 0.2, lf) * (1.0 - smoothstep(0.6, 0.75, lf));
                red = lerp(red, float3(0.09, 0.0, 0.015), dark * 0.65);
                // slanted speed lines: a few bright, a few black, each over part of the height
                float sl = (X + dy * 0.45) / 7.0;
                float slh = hash11(floor(sl) * 0.37 + 9.0);
                float slv = hash11(floor(sl) * 1.91 + 4.0) * 2.0 - 1.0;
                float sline = (1.0 - smoothstep(0.3, 0.3 + px / 3.5, abs(frac(sl) - 0.5) * 2.0)) * step(abs(v - slv), 0.25 + 0.5 * hash11(floor(sl) * 2.3));
                red = lerp(red, float3(1.0, 0.62, 0.56), step(0.93, slh) * sline * 0.4 * (1.0 - smoothstep(0.2, 1.0, v)));
                red = lerp(red, float3(0.05, 0.0, 0.01), step(slh, 0.06) * sline * 0.7);
                // two black slashes near the ends, sharp cuts across it
                float cut1 = abs(X + dy * 0.9 - W * 0.045) - 5.0;
                float cut2 = abs(X + dy * 0.9 - W * 0.972) - 8.0;
                red = lerp(red, float3(0.03, 0.0, 0.01), saturate(0.5 - min(cut1, cut2) / px));
                // a hot rim along the top, and a black edge all round
                float topD = dy + hh - Notch(X, 1.0) * hh;
                red = lerp(red, float3(1.0, 0.78, 0.7), (1.0 - smoothstep(4.0, 7.0, topD)) * 0.85);
                red = lerp(float3(0.02, 0.0, 0.01), red, smoothstep(2.0, 3.5, inR));
                o = Over(o, float4(red * aR, aR));

                // red motion streaks round it while it moves (trailing just behind it)
                float ml = v * 4.0;
                float mlh = hash11(floor(ml) * 7.7 + 1.0);
                float mlf = abs(frac(ml) - 0.5) * 2.0;
                float mseg = frac(X / (280.0 + 520.0 * mlh) + mlh * 5.0);
                float mStreak = step(0.3, mlh) * (1.0 - smoothstep(0.05, 0.05 + px / hh * 8.0, mlf)) * step(mseg, 0.6) * (mseg / 0.6);
                mStreak *= (1.0 - smoothstep(1.2, 2.2, abs(v))) * step(X, _Size.w + 60.0) * smoothstep(_Size.z - 260.0, _Size.z, X) * _Anim.z;
                float3 mCol = lerp(float3(1.0, 0.12, 0.12), float3(1.0, 0.8, 0.75), step(0.85, mlh));
                o = Over(o, float4(mCol * mStreak, mStreak));

                // the blue streak as the match starts: along where the banner was, from the left edge to its tail end, a
                // white-hot core in a blue glow with speed lines racing right, and a flare bursting at the screen's edge
                if (_Anim.w > 0.0)
                {
                    float syc = lerp(_Geo.x, _Geo.y, P.x / W);
                    float shh = max(10.0, lerp(_Geo.z, _Geo.w, P.x / W));
                    float sdy = P.y - syc;
                    float bv = sdy / (shh * 0.75);
                    float tail = _Anim.x + _Size.z - sdy * 0.45;
                    float behind = 1.0 - smoothstep(tail - 60.0, tail + 10.0, P.x);
                    float core = exp(-bv * bv * 9.0);
                    float glow = exp(-bv * bv * 1.4);
                    float blh = hash11(floor(bv * 5.0 + 40.0) * 3.1);
                    float blf = frac(P.x / (120.0 + 260.0 * blh) - _T * (3.0 + 3.0 * blh) + blh * 9.0);
                    float lines = step(0.35, blh) * step(blf, 0.4) * (blf / 0.4) * glow;
                    float fr = length(float2(P.x * 0.55, sdy)) / (shh * 2.4);
                    float fa = atan2(sdy, P.x + 1.0);
                    float spikes = pow(abs(cos(fa * 7.0 + hash11(floor(_T * 15.0)) * 6.0)), 16.0);
                    float flare = exp(-fr * 3.0) + spikes * exp(-fr * 1.3) * 0.8;
                    float3 beam = float3(0.08, 0.4, 1.0) * glow + float3(0.85, 0.96, 1.0) * core + float3(0.45, 0.8, 1.0) * lines * 0.8;
                    beam = beam * behind + float3(0.35, 0.7, 1.0) * flare;
                    float k = _Anim.w;
                    o = Over(o, float4(beam * k, saturate(glow * behind * 0.7 + flare * 0.5) * k));
                }
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                return Banner(i.uv);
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
            float4 _Glint;  // where the glint is along the words (0..1) and a thinner one trailing it

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float3 uv1 : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 uv1 : TEXCOORD1; float4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.uv1 = v.uv1; // along the words (0..1), down the letters (0 at their top, 1 at the baseline), 1 for the face
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a * i.color.a;
                float3 c = i.color.rgb;
                if (i.uv1.z > 0.5)
                {
                    // the face: silvery, lit from above, a chrome horizon across the middle, and the glint
                    float y = saturate(i.uv1.y);
                    float3 upper = lerp(float3(1.0, 1.0, 1.0), float3(0.8, 0.84, 0.95), y / 0.52);
                    float3 lower = lerp(float3(0.56, 0.6, 0.75), float3(0.92, 0.94, 1.0), (y - 0.52) / 0.48);
                    c = y < 0.52 ? upper : lower;
                    float g = i.uv1.x + (0.5 - y) * 0.06;
                    float glint = exp(-pow((g - _Glint.x) / 0.03, 2.0)) + 0.7 * exp(-pow((g - _Glint.y) / 0.01, 2.0));
                    c = lerp(c, float3(1.0, 1.0, 1.0), saturate(glint));
                }
                return float4(c * a, a);
            }
            ENDCG
        }
    }
}
