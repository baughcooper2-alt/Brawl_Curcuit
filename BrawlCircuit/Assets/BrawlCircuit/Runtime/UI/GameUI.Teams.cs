// =============================================================================
// GameUI.Teams.cs - teams in local play. With three or four seats, X (T on the keyboard, or a click on the chip at the top
// right) goes round: everyone for themselves, then P1 with P2, with P3, with P4, against the rest. Each team has a colour and a
// shape (red circle, blue square, green triangle, yellow diamond), so nobody has to tell the colours apart.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        int pickPartner; // the seat on P1's team (0: no teams)

        bool PickTeams => PickMany && pickPartner > 0 && pickPartner < pick.Count;
        int PickTeam(int seat) => !PickTeams ? seat : seat == 0 || seat == pickPartner ? 0 : 1;

        bool PickTeamsPressed()
        {
            if (!PickMany || pickTraining) return false;
            bool go = false, typing = false;
            foreach (var m in tagMenus) typing |= m.open;
            for (int h = 0; h < pick.Count; h++) go |= hands[h]?.pad is Gamepad g && !TagMenuOpen(h) && g.buttonWest.wasPressedThisFrame;
            var kb = Keyboard.current;
            go |= kb != null && !typing && kb.tKey.wasPressedThisFrame;
            if (go) NextTeams();
            return go;
        }

        void NextTeams()
        {
            pickPartner = PickTeams || pickPartner == 0 ? (pickPartner + 1) % pick.Count : 0;
            HubSfx("menu_select");
        }

        string TeamsLine()
        {
            string a = "P1", b = "";
            for (int s = 1; s < pick.Count; s++)
                if (PickTeam(s) == 0) a += "+P" + (s + 1); else b += (b.Length > 0 ? "+P" : "P") + (s + 1);
            return a + "  VS  " + b;
        }

        // The chip at the top right: how it's played, and the button that changes it.
        void DrawTeamsChip(Rect r)
        {
            var e = Event.current;
            bool over = hubMouse && r.Contains(e.mousePosition);
            Slant(Grow(r, 2), CardLean, over ? LAmber : A(LCyan, 0.85f));
            Slant(r, CardLean, Hex(over ? "#134382" : "#081A33"));
            var pad = hands[0]?.pad as Gamepad;
            var key = new Rect(r.x + 30, r.center.y - 20, 40, 40);
            DrawKey(key, pad != null ? PadKey(pad, "buttonWest") : new KeyArt { text = "T" });
            float x = key.xMax + 18;
            if (!PickTeams) FitText(new Rect(x, r.y, r.xMax - x - 24, r.height), "FREE FOR ALL", 42, Color.white, TextAnchor.MiddleCenter);
            else
            {
                TeamBadge(new Vector2(x + 20, r.center.y), 34, 0);
                FitText(new Rect(x + 42, r.y, r.xMax - x - 114, r.height), TeamsLine(), 40, Color.white, TextAnchor.MiddleCenter);
                TeamBadge(new Vector2(r.xMax - 44, r.center.y), 34, 1);
            }
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { NextTeams(); e.Use(); }
        }

        // A team's sign: its shape in white on its colour, edged in navy.
        void TeamBadge(Vector2 at, float size, int team)
        {
            Rect Box(float s) => new Rect(at.x - s / 2, at.y - s / 2, s, s);
            TeamShape(Box(size + 8), team, Hex("#081A33"));
            TeamShape(Box(size), team, Color.white);
            TeamShape(Box(size - 9), team, TeamColor(team));
        }

        static readonly Texture2D[] teamShapes = new Texture2D[4];
        static void TeamShape(Rect r, int team, Color c)
        {
            team = ((team % 4) + 4) % 4;
            if (teamShapes[team] == null)
            {
                const int n = 96;
                var t = teamShapes[team] = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "team shape " + team, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1; // (v up)
                        float d = team == 0 ? Mathf.Sqrt(u * u + v * v) - 0.92f                       // a circle
                                : team == 1 ? Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - 0.8f            // a square
                                : team == 2 ? Mathf.Max(-0.76f - v, Mathf.Abs(u) * 0.866f + v * 0.5f - 0.46f) // a triangle, point up
                                : (Mathf.Abs(u) + Mathf.Abs(v) - 0.98f) * 0.7071f;                    // a diamond
                        px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d * n / 2));
                    }
                t.SetPixels(px);
                t.Apply(true, true);
            }
            if (Event.current.type == EventType.Repaint) HTex(r, teamShapes[team], c);
        }
    }
}
