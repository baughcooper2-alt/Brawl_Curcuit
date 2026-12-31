// =============================================================================
// GameUI.Slab.cs - the menus' look (the owner's two pictures, 2026-12-31) and the pieces every page is made of. The shapes are
// drawn by Resources/BrawlCircuit/MenuSlab.shader: gradients, lines, glows and smooth slanted edges in one quad each.
//   Slab         a plate of any of these looks: NavyLook, GoldLook, a line only
//   GoldFrame    round what has the focus: bevelled gold, glowing and slowly pulsing
//   Brackets     the four corners outside a focused card, breathing
//   Chevrons     >>> beside the focused button, swaying
//   Arrow        < and > beside a value, swaying while it has the focus
//   Ribbon       IN USE / SOON across a corner
//   ActionPlate  the page's gold button, arrows at both ends
//   SwipeIn      a page's buttons coming on: from the side they are on, faster and faster, one just after another
// Reduced motion (LCalm): no pulse, no sway, nothing swipes.
// =============================================================================
using System;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static readonly Color MNavyTop = Hex("#0A2850"), MNavy = Hex("#041830"), MLine = Hex("#5AA6CB"), MBlue = Hex("#2E9BFF"),
                              MGoldTop = Hex("#FFE07A"), MGold = Hex("#FBC636"), MGoldLow = Hex("#EFA022"), MGoldPale = Hex("#FFF1B0"), MGoldDark = Hex("#8A5618"),
                              MBrown = Hex("#5A3206");

        struct Look
        {
            public Color top, mid, low, edge, glow;
            public float edgeW, glowW, inner, point, taper, corner, glint;
            public Vector4 strip;
            public Texture pic;
            public Rect picAt;  // where the whole picture lies, in the canvas's units
            public Rect picUv;  // the part of its file that is it
            public float picA;
        }

        static Look Flat(Color c) => new Look { top = c, mid = c, low = c };
        static Look NavyLook(float a = 1) => new Look { top = A(MNavyTop, a), mid = A(MNavy, a), low = A(MNavy, a), edge = MLine, edgeW = 2 };
        static Look LineLook(Color c, float w) => new Look { edge = c, edgeW = w };

        // Gold as the pictures have it: pale at the top, deep at the foot. `lit`: 0..1, how far up its pulse is.
        static Look GoldLook(float lit = 0, float glow = 0) => new Look
        {
            top = Color.Lerp(MGoldTop, MGoldPale, lit), mid = Color.Lerp(Hex("#F7BC28"), Hex("#FFE27C"), lit), low = Color.Lerp(Hex("#E9981A"), Hex("#FFC84C"), lit),
            edge = MGoldPale, edgeW = 1.5f, glow = A(Hex("#FFC22E"), glow * (0.30f + 0.65f * lit)), glowW = 26,
        };

        // The slow swell of whatever is gold and chosen: 0..1.
        float GoldPulse => LCalm ? 0.35f : 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2 / 2.2f);
        // The arrows' sway, -1..1.
        float Sway(float late = 0) => LCalm ? 0 : Mathf.Sin((Time.unscaledTime - late) * Mathf.PI * 2 / 1.5f);

        // ---------------------------------------------------------------- the plate

        static Material slabMat;
        static bool slabMissing;
        static readonly int SSize = Shader.PropertyToID("_Size"), SShape = Shader.PropertyToID("_Shape"), SLines = Shader.PropertyToID("_Lines"), SStrip = Shader.PropertyToID("_Strip"),
                            SUv = Shader.PropertyToID("_Uv"), STop = Shader.PropertyToID("_Top"), SMid = Shader.PropertyToID("_Mid"), SLow = Shader.PropertyToID("_Low"),
                            SEdge = Shader.PropertyToID("_Edge"), SGlow = Shader.PropertyToID("_Glow"), STint = Shader.PropertyToID("_Tint"), STex = Shader.PropertyToID("_MainTex");

        static bool SlabReady()
        {
            if (slabMat != null) return true;
            if (slabMissing) return false;
            var sh = Resources.Load<Shader>("BrawlCircuit/MenuSlab");
            if (sh == null) { slabMissing = true; Debug.LogWarning("[BrawlCircuit] MenuSlab.shader is missing: the menus' plates are plain"); return false; }
            slabMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        // `r` leaning about its middle by `lean` (as Slant does), in look `k`.
        static void Slab(Rect r, float lean, in Look k)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            if (!SlabReady()) { Skewed(r, lean, () => HTex(r, Tex(Color.white), slabFallback)); return; }
            var m = GUI.matrix;
            float unit = m.lossyScale.y, hw = r.width / 2, hh = r.height / 2;
            float room = (k.glow.a > 0 ? k.glowW * 1.9f : 0) + 3, reach = hw + Mathf.Abs(lean) * (hh + room) + Mathf.Abs(k.point) / 2 + room;
            slabMat.SetVector(SSize, new Vector4(hw, hh, lean, 1 / Mathf.Max(0.01f, unit)));
            slabMat.SetVector(SShape, new Vector4(k.point, k.taper, k.corner, k.inner));
            slabMat.SetVector(SLines, new Vector4(k.edgeW, k.glowW, k.pic != null ? k.picA : 0, k.glint > 0 && k.glint < 1 ? k.glint * 1.4f - 0.2f : -9));
            slabMat.SetVector(SStrip, k.strip);
            if (k.pic != null)
            {
                float sx = k.picUv.width / k.picAt.width, sy = -k.picUv.height / k.picAt.height;
                slabMat.SetTexture(STex, k.pic);
                slabMat.SetVector(SUv, new Vector4(sx, sy, k.picUv.x + (r.center.x - k.picAt.x) * sx, k.picUv.yMax + (r.center.y - k.picAt.y) * sy));
            }
            slabMat.SetVector(STop, k.top); slabMat.SetVector(SMid, k.mid); slabMat.SetVector(SLow, k.low);
            slabMat.SetVector(SEdge, k.edge); slabMat.SetVector(SGlow, k.glow); slabMat.SetVector(STint, GUI.color);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, UnityEngine.Screen.width, UnityEngine.Screen.height, 0);
            slabMat.SetPass(0);
            GL.Begin(GL.QUADS);
            for (int i = 0; i < 4; i++)
            {
                float x = i == 0 || i == 3 ? -reach : reach, y = i < 2 ? -hh - room : hh + room;
                GL.TexCoord2(x, y);
                GL.Vertex(m.MultiplyPoint3x4(new Vector3(r.center.x + x, r.center.y + y, 0)));
            }
            GL.End();
            GL.PopMatrix();
        }
        static readonly Color slabFallback = new Color(0.03f, 0.10f, 0.20f, 0.95f);

        // The rect whose leaning plate just fills `box` across (HOME's tiles are measured by their boxes).
        static Rect Unlean(Rect box, float lean) => new Rect(box.x + box.height * lean / 2, box.y, box.width - box.height * lean, box.height);

        // A strip along the foot of a leaning plate, `h` high.
        static Rect Foot(Rect r, float h, float lean) => new Rect(r.x - (r.height - h) / 2 * lean, r.yMax - h, r.width, h);

        // ---------------------------------------------------------------- what they are made of

        void NavyPlate(Rect r, float lean, float a = 1) => Slab(r, lean, NavyLook(a));
        void Shadow(Rect r, float lean, float a = 0.45f) => Slab(new Rect(r.x + 4, r.y + 9, r.width, r.height), lean, new Look { top = new Color(0, 0.02f, 0.07f, a), mid = new Color(0, 0.02f, 0.07f, a), low = new Color(0, 0.02f, 0.07f, a), glow = new Color(0, 0.02f, 0.07f, a * 0.8f), glowW = 12 });

        // Bevelled gold round `r`, standing on its own dark edge; `f`: how focused, 0 only a thin line.
        void GoldFrame(Rect r, float lean, float f, float w = 12)
        {
            float p = GoldPulse;
            if (f < 0.01f) { Slab(r, lean, LineLook(Hex("#E8B84C"), 4)); return; }
            var g = GoldLook(p, f);
            Slab(Grow(r, w * 0.55f * f), lean, new Look { edge = Color.Lerp(Hex("#F0A81F"), Hex("#FFE07A"), p), edgeW = Mathf.Lerp(4, w, f), glow = g.glow, glowW = 40 });
            Slab(Grow(r, w * 0.55f * f), lean, LineLook(A(Hex("#FFF6CC"), f), 2.6f));
            Slab(Grow(r, -w * 0.45f * f), lean, new Look { edge = A(MGoldDark, 0.9f * f), edgeW = 2.4f });
        }

        // The gold's thickness under a raised frame.
        void GoldDepth(Rect r, float lean, float f, float w = 12)
        {
            if (f < 0.01f) return;
            var g = Grow(r, w * 0.55f * f);
            Slab(new Rect(g.x + 2 * f, g.y + 12 * f, g.width, g.height), lean, new Look { top = Hex("#C98F2A"), mid = Hex("#B47A1E"), low = Hex("#8A5414"), edge = Hex("#6A3F0C"), edgeW = 2, glow = new Color(0, 0.02f, 0.07f, 0.5f * f), glowW = 16 });
        }

        void Brackets(Rect r, float lean, float f)
        {
            if (f < 0.01f) return;
            float breathe = 9 + 2.5f * Sway() + 12 * (1 - f);
            Slab(Grow(r, breathe), lean, new Look { edge = A(Color.Lerp(MGold, MGoldPale, GoldPulse), f), edgeW = 4, corner = 34 });
        }

        // >>> with its last arrow's tip at `tip` (dir -1: <<<, from the right).
        void Chevrons(Vector2 tip, float h, float f, int dir = 1)
        {
            if (f < 0.01f) return;
            float w = h * 0.36f, step = h * 0.52f;
            for (int i = 2; i >= 0; i--)
            {
                float sway = Sway(i * 0.13f) * h * 0.10f, a = f * (i == 0 ? 1 : (i == 1 ? 0.58f : 0.26f) * (LCalm ? 1 : 1 + 0.2f * Sway(i * 0.13f)));
                float x = tip.x - dir * (h * 0.30f + w / 2 + i * step - sway + 26 * (1 - f));
                var k = GoldLook(i == 0 ? GoldPulse : 0, i == 0 ? 0.9f : 0);
                k.top = A(k.top, a); k.mid = A(k.mid, a); k.low = A(k.low, a); k.edge = A(MGoldPale, a); k.edgeW = i == 0 ? 2.5f : 1.5f; k.glow = A(k.glow, k.glow.a * a);
                k.point = dir * h * 0.42f;
                Slab(new Rect(x - w / 2, tip.y - h / 2, w, h), 0.12f, k);
            }
        }

        // < (dir -1) or > beside a value, reaching outward while it has the focus.
        void Arrow(Vector2 c, float h, int dir, float f, float idle = 0.95f)
        {
            float a = Mathf.Lerp(idle, 1, f), x = c.x + dir * (f * (3 + 4 * Sway()));
            var k = GoldLook(GoldPulse * f, f * 0.8f);
            k.top = A(k.top, a); k.mid = A(k.mid, a); k.low = A(k.low, a); k.edgeW = 0; k.point = dir * h * 0.40f;
            Slab(new Rect(x - h * 0.10f, c.y - h / 2, h * 0.20f, h), 0, k);
        }

        // A gold band across the top left corner (or the top right one) of a leaning plate, `s` on it. `reach`: how far along the edges.
        void Ribbon(Rect r, float lean, string s, float reach, float wide, int size, bool right = false)
        {
            var k = GoldLook(0.2f);
            k.edgeW = 0;
            float slope = right ? 1 / (1 + lean) : 1 / (1 - lean); // (down the side for each step along the top: 45 degrees on the screen)
            float corner = -r.width / 2 - r.height / 2 / slope;
            k.strip = new Vector4(right ? -1 : 1, 1 / slope, corner + reach - wide, corner + reach);
            Slab(r, lean, k);
            // the words along the band's middle
            float mid = reach - wide / 2, x = right ? r.xMax - mid / 2 : r.x + mid / 2, y = r.y + mid * slope / 2;
            x += (r.center.y - y) * lean;
            float down = mid * slope, deg = right ? Mathf.Atan2(down, mid - lean * down) * Mathf.Rad2Deg : -Mathf.Atan2(down, mid + lean * down) * Mathf.Rad2Deg;
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.Euler(0, 0, deg), Vector3.one);
            HText(new Rect(-120, -30, 240, 60), s, size, TileInk, TextAnchor.MiddleCenter, false);
            GUI.matrix = m;
        }

        // The lines of light over and under the page that is open.
        void TabLights(Rect r, float lean)
        {
            float p = GoldPulse;
            foreach (int side in new[] { -1, 1 })
            {
                float y = side < 0 ? r.y - 10 : r.yMax + 6, shift = (r.center.y - y - 2) * lean;
                Slab(new Rect(r.center.x + shift - r.width * 0.40f, y, r.width * 0.80f, 4), lean, new Look { top = Hex("#9FD2FF"), mid = MBlue, low = MBlue, glow = A(MBlue, 0.55f + 0.35f * p), glowW = 15 });
                y += side * 6;
                Slab(new Rect(r.center.x + shift - r.width * 0.26f, y + 1, r.width * 0.62f, 2), lean, Flat(A(MBlue, 0.75f)));
            }
        }

        // The light along the foot of an open tab.
        void TabFoot(Rect r, float lean)
        {
            Slab(Foot(r, 7, lean), lean, new Look { top = Hex("#6FC0FF"), mid = MBlue, low = Hex("#1677E6"), glow = A(MBlue, 0.45f + 0.35f * GoldPulse), glowW = 14 });
        }

        // The page's gold button: a long plate pointed at both ends, three arrows running out to each. Not `on`: navy and still.
        void ActionPlate(Rect r, float f, bool on, float glint = 0)
        {
            float h = r.height, tip = h * 0.30f, w = h * 0.24f, gap = h * 0.07f, p = GoldPulse;
            var c = Look0(on, on ? p : 0);
            var body = new Rect(r.x + 3 * (w + gap), r.y, r.width - 6 * (w + gap), h);
            if (on)
            {
                var under = new Look { top = Hex("#B9801F"), mid = Hex("#8A5618"), low = Hex("#6E430E"), taper = tip, glow = A(Hex("#FFC22E"), 0.25f + 0.25f * p + 0.3f * f), glowW = 30 };
                Slab(new Rect(r.x, r.y + 6, r.width, h), 0, under);
            }
            else Slab(new Rect(r.x, r.y + 6, r.width, h), 0, new Look { top = new Color(0, 0.02f, 0.07f, 0.6f), mid = new Color(0, 0.02f, 0.07f, 0.6f), low = new Color(0, 0.02f, 0.07f, 0.6f), taper = tip });
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    float out_ = (w + gap) * i, x = side < 0 ? body.x - gap - w - out_ : body.xMax + gap + out_;
                    var k = Look0(on, on && !LCalm ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f - i * 1.1f) : 0);
                    k.point = side * tip;
                    Slab(new Rect(x - side * tip / 2 + side * (on ? f * (1.5f + 1.5f * Sway(i * 0.1f)) * (i + 1) : 0), r.y, w, h), 0, k);
                }
            c.taper = tip; c.glint = glint;
            Slab(body, 0, c);
            if (on) Slab(Grow(body, -5), 0, new Look { edge = A(MGoldPale, 0.75f), edgeW = 1.5f, taper = tip - 1 });
        }
        static Look Look0(bool on, float lit)
        {
            if (!on) return new Look { top = MNavyTop, mid = MNavy, low = MNavy, edge = A(MLine, 0.55f), edgeW = 2 };
            var k = GoldLook(lit);
            k.edge = Hex("#A8701C"); k.edgeW = 2;
            return k;
        }

        // Letters with gold running down them.
        void GoldText(Rect r, string s, int size, float a = 1)
        {
            if (Event.current.type != EventType.Repaint) return;
            var st = HFont(size, TextAnchor.MiddleLeft);
            if (!SlabReady() || st.font == null) { HText(r, s, size, A(MGold, a), TextAnchor.MiddleLeft); return; }
            HText(new Rect(r.x + 3, r.y + 5, r.width, r.height), s, size, new Color(0.10f, 0.05f, 0, 0.75f * a), TextAnchor.MiddleLeft, false);
            var m = GUI.matrix;
            float unit = m.lossyScale.y;
            int px = Mathf.Clamp(Mathf.RoundToInt(size * unit), 8, 300);
            var font = st.font;
            font.RequestCharactersInTexture(s, px);
            // (standing where HText's stand: its line is centred in `r`)
            float scale = size / (float)px, line = st.CalcSize(new GUIContent(s)).y, baseY = r.center.y - line / 2 + font.ascent * (size / (float)font.fontSize), x = r.x;
            float lit = GoldPulse * 0.5f;
            Color hi = A(Color.Lerp(Hex("#FFEFA6"), Color.white, lit * 0.6f), a * GUI.color.a), lo = A(Color.Lerp(Hex("#E9A62B"), Hex("#FFC648"), lit), a * GUI.color.a);
            float cap = size * 0.72f;
            slabMat.SetTexture(STex, font.material.mainTexture);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, UnityEngine.Screen.width, UnityEngine.Screen.height, 0);
            slabMat.SetPass(1);
            GL.Begin(GL.QUADS);
            foreach (char ch in s)
            {
                if (!font.GetCharacterInfo(ch, out var g, px)) continue;
                void V(float gx, float gy, Vector2 uv)
                {
                    GL.Color(Color.Lerp(lo, hi, Mathf.Clamp01(gy * scale / cap)));
                    GL.TexCoord2(uv.x, uv.y);
                    GL.Vertex(m.MultiplyPoint3x4(new Vector3(x + gx * scale, baseY - gy * scale, 0)));
                }
                V(g.minX, g.maxY, g.uvTopLeft); V(g.maxX, g.maxY, g.uvTopRight); V(g.maxX, g.minY, g.uvBottomRight); V(g.minX, g.minY, g.uvBottomLeft);
                x += g.advance * scale;
            }
            GL.End();
            GL.PopMatrix();
        }

        // ---------------------------------------------------------------- coming on

        const float SwipeTime = 0.46f, SwipeStep = 0.035f;
        float swipeTabAt = -10; // (a tab inside the page was opened: what is under the tabs comes on again)
        int swipeTabWas = -1;

        // How far off its place a piece still is, 1 to 0: faster and faster for two thirds of the way, then a soft landing (the
        // speeds meet, so nothing jerks).
        static float SwipeEase(float t)
        {
            if (t <= 0) return 1;
            if (t >= 1) return 0;
            const float turn = 0.7f, power = 2.2f, part = 1 / (1 + power / 2 * (1 - turn) / turn);
            if (t < turn) return 1 - part * Mathf.Pow(t / turn, power);
            float left = (1 - t) / (1 - turn);
            return (1 - part) * left * left;
        }

        // How far a piece starts from its place: just out of the window. `edge`: its side nearest the middle (0: the page's widest).
        float SwipeFrom(int side, float edge)
        {
            if (side < 0) return (edge > 0 ? edge : 960) + SideRoom + 60;
            return HW + SideRoom + 60 - (edge > 0 ? edge : screen == Screen.HubCustom ? CustX : screen == Screen.HubMain ? 960 : PageX);
        }

        // Moves what is drawn next to where it is as it comes on, from the side it is on (-1 left, 1 right), `order` places after the
        // first; hand what this returns to SwipeEnd after it. (One inside another: only the outer one moves.)
        Matrix4x4 SwipeOn(int side, float order, bool underTabs = false, float edge = 0)
        {
            return SwipeSince(side, Time.unscaledTime - (underTabs ? Mathf.Max(hubGoT, swipeTabAt) : hubGoT) - Mathf.Max(0, order) * SwipeStep, edge);
        }

        // ...the same for a piece with a start of its own, `since` seconds ago.
        Matrix4x4 SwipeSince(int side, float since, float edge = 0)
        {
            var was = GUI.matrix;
            if (swiping++ > 0 || LCalm) return was;
            float off = SwipeEase(since / SwipeTime);
            swipeShift = side * off * SwipeFrom(side, edge);
            if (off != 0) GUI.matrix = was * Matrix4x4.Translate(new Vector3(swipeShift, 0, 0));
            return was;
        }
        void SwipeEnd(Matrix4x4 was) { swiping = Mathf.Max(0, swiping - 1); if (swiping == 0) swipeShift = 0; GUI.matrix = was; }
        int swiping;
        float swipeShift; // (the mouse finds a button at the place it is coming to: HubItem)

        // A place's turn in the right-hand column: down it, then across.
        static float SwipeTurn(Rect r) => 1 + Mathf.Max(0, r.y - 260) / 160 + Mathf.Max(0, r.x - PageX) / 420;

        // Called with the open tab of a page that has them: opening another starts what is under them over.
        void SwipeTab(int open)
        {
            int key = (int)screen * 100 + open;
            if (key == swipeTabWas) return;
            if (swipeTabWas / 100 == (int)screen) swipeTabAt = Time.unscaledTime;
            swipeTabWas = key;
        }
    }
}
