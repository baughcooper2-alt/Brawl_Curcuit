// =============================================================================
// GameUI.SideBars.cs - the panels down each side of the menus and the bars running along them (the owner's two pictures,
// 2026-12-31). They reach the real edges of the window, past the 1920 x 1080 canvas, so nothing stops short on a wide one.
//   * Each page has its own panels (SideFor): how far in they come, how dark. Changing page, they slide to the next one's.
//   * The bars run up or down along the lean for good, each at its own pace: broad ones drift, thin ones overtake them.
// Under everything else on the page. Reduced motion: the bars stand still.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float SideLean = 0.34f;

        // Where a page's panels end, at the top of the canvas (the lean carries them left going down), and how dark they are.
        struct Sides { public float left, leftDark, right, rightDark, shade; }

        Sides SideFor(Screen s)
        {
            float room = SideRoom;
            switch (s)
            {
                case Screen.HubMain: return new Sides { left = 470, leftDark = 0.94f, right = 2110 + room * 0.3f, rightDark = 0.80f };
                case Screen.HubCustom: return new Sides { left = 300, leftDark = 0.62f, right = 2030, rightDark = 0.66f, shade = 0.62f };
                case Screen.HubControls: return new Sides { left = 190, leftDark = 0.70f, right = 640, rightDark = 0.93f, shade = 0.5f };
                case Screen.HubPick: return new Sides { left = 210, leftDark = 0.70f, right = 2150 + room * 0.3f, rightDark = 0.70f }; // (the fighters at both sides stand clear)
                default: return new Sides { left = 190, leftDark = 0.70f, right = 960, rightDark = 0.88f }; // (the pages with their column on the right)
            }
        }

        // The canvas's units of window beyond each side of the canvas.
        static float SideRoom { get { float k = Mathf.Min(UnityEngine.Screen.width / HW, UnityEngine.Screen.height / HH); return (UnityEngine.Screen.width / k - HW) / 2; } }
        static float TopRoom { get { float k = Mathf.Min(UnityEngine.Screen.width / HW, UnityEngine.Screen.height / HH); return (UnityEngine.Screen.height / k - HH) / 2; } }

        // A bar: how far out from its panel's edge its middle is, how wide and long, how fast it climbs (canvas units a second,
        // below 0 it falls), where it starts, and what it is made of.
        enum BarKind { Gold, Blue, Dark, Line, Edge }
        struct SideBar { public BarKind kind; public float at, w, len, speed, from; }
        static SideBar B(BarKind k, float at, float w, float len, float speed, float from) => new SideBar { kind = k, at = at, w = w, len = len, speed = speed, from = from };

        static readonly SideBar[] SideBars =
        {
            B(BarKind.Dark, 96, 176, 1500, 16, 300), B(BarKind.Blue, 250, 118, 1150, 26, 900), B(BarKind.Blue, 44, 46, 620, -38, 200),
            B(BarKind.Dark, 372, 120, 980, -22, 700), B(BarKind.Line, 330, 86, 560, 44, 1250), B(BarKind.Gold, 452, 56, 640, 34, 330),
            B(BarKind.Line, 128, 52, 380, -64, 900), B(BarKind.Edge, 24, 5, 760, 58, 100), B(BarKind.Edge, 196, 4, 420, 150, 600),
            B(BarKind.Gold, 160, 12, 210, 240, 0), B(BarKind.Blue, 296, 9, 260, 310, 500), B(BarKind.Gold, 78, 6, 130, -285, 750),
            B(BarKind.Edge, 408, 4, 300, -205, 250), B(BarKind.Gold, 540, 10, 180, 205, 1000), B(BarKind.Blue, 560, 70, 800, -30, 400),
        };

        Sides sideNow;
        Screen sideFrom = (Screen)(-1);

        void DrawSidePanels()
        {
            if (Event.current.type != EventType.Repaint) return;
            var to = SideFor(screen);
            if (sideFrom == (Screen)(-1) || LCalm) sideNow = to;
            sideFrom = screen;
            float go = 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime);
            sideNow.left = Mathf.Lerp(sideNow.left, to.left, go); sideNow.right = Mathf.Lerp(sideNow.right, to.right, go);
            sideNow.leftDark = Mathf.Lerp(sideNow.leftDark, to.leftDark, go); sideNow.rightDark = Mathf.Lerp(sideNow.rightDark, to.rightDark, go);
            sideNow.shade = Mathf.Lerp(sideNow.shade, to.shade, go);

            float room = SideRoom, over = TopRoom, top = -over, h = HH + over * 2;
            // the room falling dark toward the sides, to the window's own edges
            if (sideNow.shade > 0.01f)
            {
                HTex(new Rect(-room, top, room + 560, h), Grad(A(LNavy, 1), A(LNavy, 0)), new Color(1, 1, 1, sideNow.shade * 0.8f));
                HTex(new Rect(960, top, HW + room - 960, h), Grad(A(LNavy, 0), A(LNavy, 1)), new Color(1, 1, 1, sideNow.shade));
            }
            SidePanel(-1, sideNow.left, sideNow.leftDark, room, top, h);
            SidePanel(1, sideNow.right, sideNow.rightDark, room, top, h);
        }

        // The whole window darkened under a panel that has opened over the page.
        void DimWindow(float a) => HTex(new Rect(-SideRoom, -TopRoom, HW + SideRoom * 2, HH + TopRoom * 2), Tex(Color.white), A(LNavy, a));

        // One side: its panel from `edge` (where it is at the canvas's top) out past the window, the bars along it, its gold line.
        void SidePanel(int side, float edge, float dark, float room, float top, float h)
        {
            float mid = edge - (top + h / 2) * SideLean; // (the edge halfway down)
            float outer = side < 0 ? -room - h * SideLean / 2 - 60 : HW + room + h * SideLean / 2 + 60;
            float wide = Mathf.Abs(outer - mid);
            if ((outer - mid) * side <= 0) return;
            var r = new Rect(side < 0 ? outer : mid, top, wide, h);
            Slab(r, SideLean, new Look { top = A(Hex("#213650"), dark), mid = A(Hex("#17294A"), dark), low = A(Hex("#0B1830"), dark) });
            float now = LCalm ? 0 : Time.unscaledTime;
            foreach (var b in SideBars)
            {
                if (b.at + b.w / 2 > wide) continue;
                float way = h + b.len, y = top + h - Mathf.Repeat(b.from + now * b.speed, way), cy = y + b.len / 2;
                // (it slides along the lean: its middle is wherever that line is at its height)
                // (under a page's column: the broad ones keep to its far side, away from the words)
                float at = b.at > 150 ? b.at + Mathf.Max(0, side < 0 ? 0 : HW + room - mid - 510) : b.at, x = edge + side * at - cy * SideLean;
                var br = new Rect(x - b.w / 2, y, b.w, b.len);
                Slab(br, SideLean, BarLook(b.kind));
            }
            // the panel's own edge
            Slab(new Rect(mid - (side < 0 ? 13 : 0), top, 13, h), SideLean, new Look { top = Hex("#F6CC5C"), mid = Hex("#E9B548"), low = Hex("#BE8630") });
            Slab(new Rect(mid + side * 26 - 2, top, 3.5f, h), SideLean, Flat(A(Hex("#3E93B4"), 0.55f)));
        }

        static Look BarLook(BarKind k)
        {
            switch (k)
            {
                case BarKind.Gold: return new Look { top = Hex("#F6CE60"), mid = Hex("#E2AE46"), low = Hex("#BC842F") };
                case BarKind.Blue: return new Look { top = A(Hex("#264A6C"), 0.80f), mid = A(Hex("#1D3A5B"), 0.80f), low = A(Hex("#172E4B"), 0.80f) };
                case BarKind.Dark: return new Look { top = A(Hex("#0C1D38"), 0.72f), mid = A(Hex("#0A1830"), 0.76f), low = A(Hex("#071428"), 0.80f) };
                case BarKind.Line: return LineLook(A(Hex("#3E93B4"), 0.85f), 3.5f);
                default: return Flat(A(Hex("#4AA3C6"), 0.8f));
            }
        }
    }
}
