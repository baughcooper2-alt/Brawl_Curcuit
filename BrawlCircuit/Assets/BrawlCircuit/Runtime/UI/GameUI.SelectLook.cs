// =============================================================================
// GameUI.SelectLook.cs - the fighter select's look (the same family as the title menu): slanted plates with glowing
// edges, the title menu's lettering (Passion One, leaning), cards with name bars. Drawing only: what the buttons do
// and where the hands can press stays in GameUI.cs / GameUI.Select.cs.
// =============================================================================
using System;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float PlateLean = 0.25f; // how far plates and boxes lean (x per unit of height), like the art's panels

        GUIStyle selHead, selBrand, selBtn, selTileName, selName, selPanelP, selPanelKind, selRowLabel, selRowValue, selJoin,
            selFooter, selStock, selRandomQ, selTileQ, selRowSolo, selSmallBtn, selSmallBtnLeft;

        static Color SelNavy => new Color(0.04f, 0.07f, 0.16f, 0.94f);
        static Color SelEdge => new Color(0.2f, 0.75f, 1f);

        Font LookFont => titleFont != null ? titleFont : title.font;

        void SelStyles()
        {
            if (selHead != null) return;
            if (titleFont == null) titleFont = Resources.Load<Font>("BrawlCircuit/Fonts/PassionOne-Bold"); // (not LoadMenu: that goes looking for the old main menu's pictures)
            GUIStyle S(int size, TextAnchor a) => new GUIStyle(GUI.skin.label)
            {
                font = LookFont, fontSize = size, alignment = a, clipping = TextClipping.Overflow, wordWrap = false,
                normal = { textColor = Color.white },
            };
            selHead = S(46, TextAnchor.MiddleLeft);
            selBrand = S(30, TextAnchor.MiddleLeft);
            selBtn = S(20, TextAnchor.MiddleCenter);
            selTileName = S(14, TextAnchor.MiddleCenter);
            selName = S(28, TextAnchor.MiddleLeft);
            selPanelP = S(32, TextAnchor.MiddleLeft);
            selPanelKind = S(22, TextAnchor.MiddleLeft);
            selRowLabel = S(13, TextAnchor.UpperLeft);
            selRowValue = new GUIStyle(small) { alignment = TextAnchor.LowerLeft, clipping = TextClipping.Clip, wordWrap = false, normal = { textColor = new Color(0.86f, 0.9f, 1f) } };
            selRowSolo = new GUIStyle(selRowValue) { alignment = TextAnchor.MiddleLeft };
            selJoin = S(24, TextAnchor.MiddleCenter);
            TextColor(selJoin, new Color(0.55f, 0.62f, 0.78f));
            selSmallBtn = S(16, TextAnchor.MiddleCenter);
            selSmallBtnLeft = S(16, TextAnchor.MiddleLeft);
            selFooter = S(26, TextAnchor.MiddleLeft);
            selStock = S(20, TextAnchor.MiddleCenter);
            selRandomQ = S(130, TextAnchor.MiddleCenter);
            selTileQ = S(64, TextAnchor.MiddleCenter);
        }

        // Runs `draw` with the GUI leaning (a shear about the line y = pivotY: things above it shift right). Built
        // from matrices in the UI's own coordinates (GUIUtility's pivot helpers take raw screen pixels).
        static void Leaning(float pivotY, float lean, Action draw)
        {
            var m = GUI.matrix;
            var shear = Matrix4x4.identity;
            shear.m01 = -lean;
            shear.m03 = lean * pivotY;
            GUI.matrix = m * shear;
            try { draw(); }
            finally { GUI.matrix = m; }
        }

        // Scales the GUI about a point (in the UI's coordinates), like Leaning.
        static void ScaledAbout(Vector2 c, float k, Action draw)
        {
            if (Mathf.Approximately(k, 1)) { draw(); return; }
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.Translate(new Vector3(c.x, c.y, 0)) * Matrix4x4.Scale(new Vector3(k, k, 1)) * Matrix4x4.Translate(new Vector3(-c.x, -c.y, 0));
            try { draw(); }
            finally { GUI.matrix = m; }
        }

        // A slanted plate: `fill`, a glowing `edge` (width 0: none).
        static void Plate(Rect r, Color fill, Color edge, int edgeW = 2, float lean = PlateLean)
        {
            Leaning(r.center.y, lean, () =>
            {
                Fill(r, fill, false);
                if (edgeW > 0)
                {
                    Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(edge.r, edge.g, edge.b, edge.a * 0.25f), 3);
                    Frame(r, edge, edgeW);
                }
            });
        }

        // The art's lettering: leaning, a thin dark outline and a soft shadow down and right.
        static void LeanText(Rect r, string text, GUIStyle st, Color fill, float outline = 1.5f, float lean = 0.22f)
        {
            Leaning(r.center.y, lean, () =>
            {
                var old = st.normal.textColor;
                TextColor(st, new Color(0, 0, 0, 0.5f));
                float sh = Mathf.Max(2, st.fontSize * 0.06f);
                GUI.Label(new Rect(r.x + sh, r.y + sh * 1.2f, r.width, r.height), text, st);
                TextColor(st, old);
                OutlinedText(r, text, st, fill, outline);
            });
        }

        // A chevron (◀ / ▶ without needing the glyph, which the fonts may not have): pointing left (dir -1) or right
        // (+1). A smooth texture (two round-ended strokes meeting at the tip), drawn tinted.
        static Texture2D chevronR, chevronL, padTex;

        static Texture2D ChevronTex(int dir)
        {
            ref Texture2D t = ref (dir > 0 ? ref chevronR : ref chevronL);
            if (t != null) return t;
            const int N = 64;
            t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            float tx = dir > 0 ? 46 : 18, bx = dir > 0 ? 20 : 44;
            var tip = new Vector2(tx, 32);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Min(SdCapsule(p, tip, new Vector2(bx, 8), 6), SdCapsule(p, tip, new Vector2(bx, 56), 6));
                    px[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d));
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static void Chevron(Vector2 c, int dir, float size, Color col, float width = 3)
        {
            var old = GUI.color;
            GUI.color = col;
            var r = new Rect(c.x - size * 0.6f, c.y - size * 0.6f, size * 1.2f, size * 1.2f);
            GUI.DrawTexture(r, ChevronTex(dir));
            GUI.color = old;
        }

        // A gamepad outline (the empty slots' "join" picture): body, grips, a d-pad and four buttons cut out.
        static Texture2D PadTex()
        {
            if (padTex != null) return padTex;
            const int W = 128, H = 80;
            padTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2(x + 0.5f, H - 1 - y + 0.5f); // (rows from the top)
                    float body = Mathf.Min(SdRoundBox(p, new Vector2(64, 32), new Vector2(46, 20), 16),
                        Mathf.Min(SdCapsule(p, new Vector2(30, 34), new Vector2(20, 64), 15), SdCapsule(p, new Vector2(98, 34), new Vector2(108, 64), 15)));
                    float dpad = Mathf.Min(SdRoundBox(p, new Vector2(38, 34), new Vector2(11, 3.5f), 1.5f), SdRoundBox(p, new Vector2(38, 34), new Vector2(3.5f, 11), 1.5f));
                    float btn = float.MaxValue;
                    foreach (var b in new[] { new Vector2(90, 24), new Vector2(90, 44), new Vector2(80, 34), new Vector2(100, 34) })
                        btn = Mathf.Min(btn, (p - b).magnitude - 4.5f);
                    float d = Mathf.Max(body, -Mathf.Min(dpad, btn)); // the body with the controls cut out
                    px[y * W + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d));
                }
            padTex.SetPixels(px);
            padTex.Apply();
            return padTex;
        }

        static void PadIcon(Rect r, Color col)
        {
            var old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(r, PadTex(), ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        // A header button: a slanted navy plate with a cyan edge (yellow when a hand or the mouse is on it).
        bool LookButton(Rect r, string text, bool on, Action act, GUIStyle st = null)
        {
            bool pressed = HotButton(r, "", flat, act);
            string key = "btn" + text + (int)r.x + "," + (int)r.y;
            if (pressed) SelPressed(key);
            // lit eased in and out, a little growth and a squeeze when clicked, like the menu's boxes (GameUI.SelectFeel.cs)
            float hv = SelHover(key, r.Contains(Event.current.mousePosition) || HandOver(r, out _), true);
            var m0 = GUI.matrix;
            float grow = (1 + ((SelFeel != null ? SelFeel.hoverScale : 1.012f) - 1) * 2.5f * SelEase(hv)) * SelSqueeze(key);
            if (!SelCalm && grow != 1) GUIUtility.ScaleAroundPivot(Vector2.one * grow, r.center);
            Plate(r, on ? new Color(0.12f, 0.2f, 0.42f, 0.95f) : SelNavy, Color.Lerp(SelEdge, Sun, hv), hv > 0.5f ? 3 : 2);
            FitLeanText(new Rect(r.x + 6, r.y, r.width - 12, r.height), text, st ?? selBtn, on ? Sun : Color.white);
            GUI.matrix = m0;
            return pressed;
        }

        // LeanText that never spills out of its box: the font steps down until the words fit (leaning included).
        static void FitLeanText(Rect r, string text, GUIStyle st, Color fill, float outline = 1.5f, float lean = 0.22f)
        {
            int size = st.fontSize;
            var gc = new GUIContent(text);
            float room = r.width - outline * 2 - lean * r.height * 0.5f;
            while (st.fontSize > 8 && st.CalcSize(gc).x > room) st.fontSize--;
            LeanText(r, text, st, fill, outline, lean);
            st.fontSize = size;
        }

        // ◀ / ▶ arrow button: just the chevron, brighter under a hand or the mouse.
        bool LookArrow(Rect r, int dir, Action act)
        {
            bool pressed = HotButton(r, "", flat, act);
            float hv = SelHover("arrow" + dir + "," + (int)r.x + "," + (int)r.y, r.Contains(Event.current.mousePosition) || HandOver(r, out _));
            Chevron(r.center + new Vector2(dir * 2 * SelEase(hv), 0), dir, Mathf.Min(r.width, r.height) * 0.42f, Color.Lerp(SelEdge, Sun, hv), Mathf.Lerp(2.5f, 3.5f, hv));
            return pressed;
        }

        // A player panel's setting: a dark box, its name small on top, the value under it, ◀ ▶ at its ends.
        void LookRow(Rect box, string label, string value, Action prev, Action next)
        {
            Fill(box, new Color(0.02f, 0.04f, 0.1f, 0.75f), false);
            Frame(box, new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.35f), 1);
            float aw = Mathf.Min(24, box.height);
            if (prev != null) LookArrow(new Rect(box.x, box.y, aw, box.height), -1, prev);
            if (next != null) LookArrow(new Rect(box.xMax - aw, box.y, aw, box.height), 1, next);
            var inner = new Rect(box.x + aw + 2, box.y, box.width - 2 * aw - 4, box.height);
            if (string.IsNullOrEmpty(label))
                GUI.Label(inner, value, selRowSolo);
            else
            {
                LeanText(new Rect(inner.x, inner.y - 1, inner.width, inner.height * 0.5f), label, selRowLabel, Color.white, 1);
                GUI.Label(new Rect(inner.x, inner.y, inner.width, inner.height - 1), value, selRowValue);
            }
        }

        // The fighter select's background: the BrawlCircuit/SelectBurst shader (an ink-and-light burst in the select's blues:
        // see the shader), its burst behind the player panels and a bloom in each player's colour behind their fighter,
        // flaring as their chip lands. It's drawn into a texture (RenderBackdrop, from GameLoop.Update) and scaled up to the
        // screen: on High (SETTINGS > PERFORMANCE) every frame, moving, at most 540 pixels tall; on Medium and Low, or with
        // SETTINGS > GRAPHICS > SELECT BACKGROUND on STILL, a still picture of it, drawn once and again only when the panels move. (Plain navy if the shader's missing.)
        const int BurstLines = 540, StillLines = 1080; // its height in pixels, moving / still (at most the screen's)
        const float StillTime = 7.25f;                 // the moment the still picture shows
        static Material burstMat;
        RenderTexture burstTex;
        Vector4 stillOf = new Vector4(-1, 0, 0, 0);     // the panels' layout the still picture was drawn for
        readonly Vector4[] blooms = new Vector4[4], bloomCols = new Vector4[4];

        void SelectBackdrop(float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.05f, 0.15f), false);
            if (burstTex != null && burstTex.IsCreated()) GUI.DrawTexture(new Rect(0, 0, w, h), burstTex);
        }

        // Draws the background's texture, while the select is up (a texture can't be drawn into in the middle of the menus).
        public void RenderBackdrop()
        {
            if (game.mode != GameLoop.Mode.Menu || screen != Screen.Select) return;
            if (burstMat == null)
            {
                var sh = Shader.Find("BrawlCircuit/SelectBurst");
                if (sh == null) return;
                burstMat = new Material(sh);
            }
            bool still = game.performance < GameLoop.PerformanceHigh || game.selectBgStill; // (SETTINGS > GRAPHICS > SELECT BACKGROUND)
            int sw = UnityEngine.Screen.width, sh2 = UnityEngine.Screen.height;
            int th = Mathf.Min(sh2, still ? StillLines : BurstLines), tw = Mathf.Max(1, Mathf.RoundToInt((float)th * sw / sh2));
            if (burstTex == null || !burstTex.IsCreated() || burstTex.width != tw || burstTex.height != th)
            {
                if (burstTex != null)
                {
                    burstTex.Release();
                    UnityEngine.Object.Destroy(burstTex);
                }
                burstTex = new RenderTexture(tw, th, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                burstTex.Create();
                stillOf.x = -1;
            }
            // (the panels where they were last drawn; positions in screen heights, y down)
            const float h = 720;
            float w = sw * h / sh2;
            int n = Mathf.Min(game.players.Count, 4);
            var first = panelRects[0];
            var focus = new Vector4(w * 0.5f / h, 0.62f, 0.8f, 0);
            if (n > 0 && first.width > 0)
            {
                float right = panelRects[n - 1].xMax + (n < 4 ? 98 : 0); // (and the add buttons after them)
                focus = new Vector4((first.x + right) * 0.5f / h, first.center.y / h, 0.8f, 0);
            }
            if (still)
            {
                var layout = new Vector4(n, focus.x, focus.y, w);
                if (layout == stillOf) return; // (already showing)
                stillOf = layout;
            }
            for (int i = 0; i < 4; i++)
            {
                var r = panelRects[i];
                if (i >= n || r.width <= 0)
                {
                    blooms[i] = bloomCols[i] = Vector4.zero;
                    continue;
                }
                float flare = still ? 0 : Mathf.Exp(-(Time.unscaledTime - pickedAt[i]) / 0.45f);
                blooms[i] = new Vector4((r.x + r.width * 0.25f) / h, (r.y + r.height * 0.6f) / h, r.height * (1.25f + 0.5f * flare) / h, 0.7f + 0.9f * flare);
                var c = Color.Lerp(SelEdge, PortColor(i), 0.45f);
                bloomCols[i] = new Vector4(c.r, c.g, c.b, 1);
            }
            burstMat.SetFloat("_Aspect", w / h);
            burstMat.SetFloat("_T", still ? StillTime : Mathf.Repeat(Time.unscaledTime, 3600));
            burstMat.SetVector("_Focus", focus);
            burstMat.SetVectorArray("_Blooms", blooms);
            burstMat.SetVectorArray("_BloomCols", bloomCols);
            var was = RenderTexture.active;
            Graphics.Blit(Texture2D.whiteTexture, burstTex, burstMat);
            RenderTexture.active = was;
        }

        // A square is someone's pick: the first player (choosing or locked in) whose fighter it is, else -1.
        int PickerOf(int tile)
        {
            for (int t = 0; t < game.players.Count; t++)
                if (TileOfPick(PickOf(t)) == tile) return t;
            return -1;
        }
    }
}
