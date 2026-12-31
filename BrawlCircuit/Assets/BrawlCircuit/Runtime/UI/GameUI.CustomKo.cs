// =============================================================================
// GameUI.CustomKo.cs - CUSTOMIZE > KO: the effect that bursts back into the screen when this fighter knocks somebody out. Their
// own one across the top, the standard ones under it (View/KoStyles.cs). The focused one plays past the fighter as it would in a
// match; A picks it (and plays it again), APPLY keeps it (PlayerPrefs "bc.cos.<id>.ko"). A locked one can be watched, not
// picked: it says the mastery level that opens it. With reduced motion one plays only when it's pressed.
// =============================================================================
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float KoDwell = 0.15f; // (the focus passing over a tile doesn't set it off)
        KoShow koShow;
        string custPickKo, koFocus;  // the one picked and not applied yet; the tile the focus is on
        float koFocusAt;
        bool koPlayed;
        static Material koPane;

        // The KO effect applied to a fighter (KoStyles id), kept by APPLY; only an open one is ever saved.
        internal static string CustomKo(string id) => KoStyles.Of(PlayerPrefs.GetString("bc.cos." + id + ".ko", ""), id).id;

        void LeaveCustomKo()
        {
            custPickKo = koFocus = null;
            koShow?.Destroy();
            koShow = null;
        }

        // Its clock, once a frame (HubPedestals).
        void TickKoShow()
        {
            if (koShow == null) return;
            if (screen != Screen.HubCustom || custTab != CustKo) { LeaveCustomKo(); return; }
            koShow.Update(Time.unscaledDeltaTime);
        }

        // The effect playing, over the room and the fighter and under the roster and the column.
        void DrawKoShow()
        {
            var t = custTab == CustKo ? koShow?.Live : null;
            if (t == null || Event.current.type != EventType.Repaint) return;
            if (koPane == null)
            {
                var sh = Shader.Find("BrawlCircuit/FxSheet");
                if (sh == null) return;
                koPane = new Material(sh);
                koPane.SetVector("_Frame", new Vector4(1, 1, 0, 0));
                koPane.SetFloat("_Additive", 0);
                koPane.SetFloat("_Pre", 1);
                koPane.SetFloat("_ZTest", 8); // (Always)
            }
            Graphics.DrawTexture(new Rect(0, 0, 1920, 1080), t, new Rect(0, 0, 1, 1), 0, 0, 0, 0, Color.white, koPane);
        }

        void CustKoGrid(string applied)
        {
            if (koShow == null) koShow = new KoShow(game.transform);
            string on = null;
            float y = 270;
            var all = KoStyles.For(customId);
            for (int i = 0, k = 0; i < all.Count; i++)
            {
                var ko = all[i];
                bool own = ko.fighter != null, open = KoOpen(customId, ko);
                string id = "ko" + i;
                var r = own ? new Rect(CustX + 14, y, 640, 188) : new Rect(CustX + 14 + k % 3 * 220, y + k / 3 * 188, 200, 172);
                var swipe = SwipeOn(1, own ? 1 : 2 + k % 3 * 0.8f + k / 3 * 1.6f, true);
                if (own) y += 204; else k++;
                bool press = HubItem(id, r), chosen = (custPickKo ?? applied) == ko.id;
                KoTile(id, r, ko, own, open, chosen, applied == ko.id);
                SwipeEnd(swipe);
                if (press)
                {
                    if (open) custPickKo = ko.id;
                    HubSfx(open ? "menu_select" : "error");
                    koShow.Play(ko);
                    koPlayed = true;
                    koFocus = id;
                }
                if (!HubOn(id)) continue;
                on = id;
                if (koFocus != id) { koFocus = id; koFocusAt = Time.unscaledTime; koPlayed = false; }
                if (koPlayed || LCalm || Time.unscaledTime - koFocusAt < KoDwell || Event.current.type != EventType.Repaint) continue;
                koPlayed = true;
                koShow.Play(ko);
            }
            if (on == null) koFocus = null; // (coming back to it plays it again)
        }

        // One effect: its burst, its name on the foot (gold: focused or picked), a ribbon on the one in use, a lock and the level on
        // a locked one. The fighter's own is a wide one, its name beside the picture with their icon.
        void KoTile(string id, Rect r, KoStyle ko, bool own, bool open, bool chosen, bool used)
        {
            float f = LFocusAmt(id);
            ScaledAbout(r.center, Mathf.Lerp(1, own ? 1.025f : LFocusScale, f) * HubSquish(id), () =>
            {
                float lit = Mathf.Max(f, chosen && !used ? 0.75f : 0); // (the one picked keeps its gold while the focus is on APPLY)
                bool ink = lit > 0.5f;
                CustPlate(r, lit, ResLean);
                var inside = Grow(r, -3);
                var pic = own ? new Rect(inside.x, inside.y, inside.height * 1.56f, inside.height) : new Rect(inside.x, inside.y, inside.width, inside.height - 42);
                var still = koShow.Still(ko);
                var shade = open ? Color.white : new Color(0.3f, 0.34f, 0.44f, 1);
                if (still != null) Skewed(r, ResLean, () => HTex(pic, still, shade, ScaleMode.ScaleAndCrop));
                var name = own ? new Rect(pic.xMax, inside.y, inside.xMax - pic.xMax, inside.height) : Foot(Grow(r, -1.5f), 44, ResLean);
                Slab(name, ResLean, new Look { top = Hex("#12294F"), mid = Hex("#0F2448"), low = Hex("#0B1E3E") });
                if (lit > 0.01f) { var k = GoldLook(GoldPulse); k.edgeW = 0; k.top.a = k.mid.a = k.low.a = lit > 0.7f ? 1 : lit; Slab(name, ResLean, k); }
                var tint = ink ? TileInk : open ? Color.white : HMuted;
                if (own)
                {
                    var icon = Kit("icons/stock-" + KitId(customId) + ".png");
                    if (icon != null) HTex(new Rect(name.center.x - 40, name.y + 14, 80, 80), icon, shade, ScaleMode.ScaleToFit);
                    FitText(new Rect(name.x + 20, name.y + 92, name.width - 40, 78), ko.name, 60, tint, TextAnchor.MiddleCenter, !ink);
                }
                else FitText(new Rect(name.x + 10, name.y, name.width - 20, name.height), ko.name, 32, tint, TextAnchor.MiddleCenter, !ink);
                if (!open)
                {
                    HTex(new Rect(pic.center.x - 20, pic.center.y - 46, 40, 40), Bc("Icons/lock.png"), Color.Lerp(MGold, MGoldPale, 0.25f), ScaleMode.ScaleToFit);
                    HText(new Rect(pic.x, pic.center.y - 6, pic.width, 50), "LEVEL " + ko.level, 42, MGold);
                }
                if (used) Ribbon(Grow(r, -2), ResLean, "IN USE", 118, 46, 30);
                Brackets(r, ResLean, f);
            });
        }
    }
}
