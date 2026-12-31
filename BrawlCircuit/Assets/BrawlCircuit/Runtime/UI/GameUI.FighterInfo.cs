// =============================================================================
// GameUI.FighterInfo.cs - CUSTOMIZE > INFO: who the fighter in the room is. The character select's own bars (weight, run
// speed, air speed, jumps), the country they come from, their bio, and a line of theirs.
// The words are in StreamingAssets/data/fighter_info.json; whatever is missing there shows as [Coming soon...].
// =============================================================================
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const string InfoSoon = "[Coming soon...]";
        object infoData; // (fighter_info.json's "fighters", read once)
        bool infoRead;

        // One of a fighter's words ("origin", "bio", "quote"), or null while it isn't written.
        string FighterInfo(string id, string key)
        {
            if (!infoRead)
            {
                infoRead = true;
                try { infoData = Json.Obj(Json.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "data", "fighter_info.json"))), "fighters"); }
                catch (System.Exception e) { Debug.LogWarning("[BrawlCircuit] fighter_info.json: " + e.Message); }
            }
            string s = Json.Str(Json.Obj(infoData, id), key, null);
            return string.IsNullOrWhiteSpace(s) ? null : s;
        }

        void CustInfoPage(string id)
        {
            var swipe = SwipeOn(1, 1, true);
            DrawFighterStats(id, new Rect(CustX + 10, 276, CustW - 20, 170));
            SwipeEnd(swipe);

            string origin = FighterInfo(id, "origin"), bio = FighterInfo(id, "bio"), quote = FighterInfo(id, "quote");
            var from = new Rect(CustX + 10, 470, CustW - 20, 72);
            swipe = SwipeOn(1, 2.5f, true);
            CustPlate(from, 0, CardLean);
            InfoTag(new Rect(from.x, from.y, 150, from.height), "ORIGIN");
            FitText(new Rect(from.x + 178, from.y, from.width - 200, from.height), origin?.ToUpperInvariant() ?? InfoSoon, 46, origin != null ? Color.white : HSilver, TextAnchor.MiddleLeft);
            SwipeEnd(swipe);

            var about = new Rect(CustX + 10, 566, CustW - 20, 206);
            swipe = SwipeOn(1, 4f, true);
            CustPlate(about, 0, CardLean);
            InfoTag(new Rect(about.x, about.y, 150, about.height), "BIO");
            FitBody(new Rect(about.x + 178, about.y + 12, about.width - 208, about.height - 24), bio ?? InfoSoon, 32, bio != null ? Color.white : HSilver);
            SwipeEnd(swipe);

            var says = new Rect(CustX + 10, 796, CustW - 20, 150);
            swipe = SwipeOn(1, 5.5f, true);
            CustPlate(says, 0, CardLean);
            InfoTag(new Rect(says.x, says.y, 150, says.height), "QUOTE");
            FitBody(new Rect(says.x + 178, says.y + 12, says.width - 208, says.height - 24), quote != null ? "\u201C" + quote + "\u201D" : InfoSoon, 40, quote != null ? MGold : HSilver);
            SwipeEnd(swipe);
        }

        void InfoTag(Rect r, string s)
        {
            Slab(r, CardLean, BlockLook);
            HText(r, s, 38, Color.white);
        }

        // Wrapped body type, its size brought down (from `max`, never under 20) until it fits the box.
        void FitBody(Rect r, string s, int max, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            var text = new GUIContent(s);
            int size = max;
            while (size > 20 && HFont(size, TextAnchor.MiddleLeft, true).CalcHeight(text, r.width) > r.height) size--;
            HBody(r, s, size, c, TextAnchor.MiddleLeft);
        }
    }
}
