// =============================================================================
// GameUI.Story.cs - PLAY's STORY (its chapters and words: data/story.json; the rules: Sim/Modes/StoryRun.cs).
//   the map     ten chapters on a wire across the Circuit: each one finished lights its lamp and the next opens
//   the talks   before and after a fight: the stage behind, whoever's talking lit, their words on a plate
//   a loss      again, or back to the map
// How far you are is kept in PlayerPrefs (bc.story.done).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const string StoryKey = "bc.story.done", StoryLevelKey = "bc.story.level";
        StoryRun story;                       // the chapter being played (null: the map)
        List<StoryLine> talk;                 // the talk on now (null: none)
        int talkAt, talkHeard;
        bool talkAfter;
        float storyAt, talkSince;             // when this view came up; when this line did
        int storyLit = -1;                    // the chapter just finished: its lamp comes on
        int storyLevel = -1;

        int StoryDone => Mathf.Clamp(PlayerPrefs.GetInt(StoryKey, 0), 0, Story.Chapters.Count);
        bool StoryFull => screen == Screen.HubStory;               // (its own whole screen: no menu tabs over it)
        bool StoryLost => StoryFull && story != null && story.played && !story.won;

        void StoryView() { storyAt = talkSince = Time.unscaledTime; hubFocus = null; hubSpots.Clear(); }

        void DrawHubStory()
        {
            if (storyLevel < 0) storyLevel = Mathf.Clamp(PlayerPrefs.GetInt(StoryLevelKey, 1), 0, 2);
            if (talk != null) DrawTalk(); else DrawStoryMap();
        }

        public void StoryStart(int at)
        {
            story = new StoryRun(at, storyLevel < 0 ? 1 : storyLevel);
            story.Rage += w => { var c = game.Cpu(w.fighters.Count - 1); if (c != null) c.level = Mathf.Min(9, c.level + 1); };
            screen = Screen.HubStory;
            OpenTalk(false);
        }

        void OpenTalk(bool after)
        {
            talkAfter = after;
            talk = after ? story.chapter.after : story.chapter.before;
            talkAt = talkHeard = 0;
            StoryView();
            if (talk.Count == 0) TalkOver();
        }

        void TalkOver()
        {
            talk = null;
            if (!talkAfter) { StoryFight(); return; }
            // the chapter's done: its lamp, and the next one opens
            if (story.at >= StoryDone) { PlayerPrefs.SetInt(StoryKey, story.at + 1); PlayerPrefs.Save(); storyLit = story.at; }
            story = null;
            StoryView();
        }

        void StoryFight()
        {
            var control = LeadControl();
            var line = new List<PlayerSetup>();
            foreach (var s in story.seats) line.Add(SetupOf(s, control));
            HubSfx("pick_ready");
            game.StartRun(story, story.chapter.stage, false, line.ToArray());
        }

        // The fight's over (GameUI.RunOver).
        void StoryOver(StoryRun s)
        {
            story = s;
            screen = Screen.HubStory;
            talk = null;
            if (s.won) OpenTalk(true); else StoryView();
        }

        // B: past the talk, off the panel, out of the map (false).
        bool StoryBack()
        {
            if (talk != null) { TalkOver(); return true; }
            if (StoryLost) { story = null; StoryView(); HubSfx("menu_back", 0.6f); return true; }
            return false;
        }

        // ---------------------------------------------------------------- the map

        static readonly Dictionary<string, Texture2D> storyShots = new Dictionary<string, Texture2D>();
        Texture2D StoryShot(string stage, bool big)
        {
            string key = (big ? "previews/" : "thumbs/") + stage;
            if (storyShots.TryGetValue(key, out var t) && t != null) return t;
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "backdrops", key + ".jpg");
            if (!System.IO.File.Exists(path)) return null;
            t = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.LoadImage(System.IO.File.ReadAllBytes(path), true);
            return storyShots[key] = t;
        }

        static Rect StoryCard(int i) => new Rect(84 + i % 5 * 356 + (i >= 5 ? 28 : 0), i < 5 ? 262 : 610, 324, 246);

        void DrawStoryMap()
        {
            float now = Time.unscaledTime, t = now - storyAt;
            bool calm = game.reducedMotion;
            int done = StoryDone, n = Story.Chapters.Count;
            bool all = done >= n;
            // the Circuit in the dark, lighter with every lamp
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), new Color(0.01f, 0.03f, 0.09f, Mathf.Lerp(0.90f, 0.55f, done / (float)n)));
            if (all) HTex(new Rect(-200, -500, 2320, 1500), GoldGlow(), new Color(1, 0.78f, 0.3f, 0.35f));

            var head = new Rect(70, 52, 690, 112);
            Slant(Grow(head, 3), CardLean, LCyan);
            Slant(head, CardLean, Hex("#081A33"));
            var no = new Rect(head.x, head.y, 200, head.height);
            Slant(no, CardLean, LAmber);
            HText(no, done + "/" + n, 78, TileInk, TextAnchor.MiddleCenter, false);
            FitText(new Rect(head.x + 236, head.y, head.width - 270, head.height), Story.Name, 92, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < 3; i++)
            {
                string id = "sd" + i;
                var r = new Rect(1090 + i * 256, 66, 240, 84);
                bool press = HubItem(id, r), on = storyLevel == i;
                float f = LFocusAmt(id);
                int d = i;
                ScaledAbout(r.center, Mathf.Lerp(1, 1.03f, f) * HubSquish(id), () =>
                {
                    CustPlate(r, f, CardLean);
                    if (on) Slant(r, CardLean, LAmber);
                    FitText(Inset(r, 0.08f, 0.05f), ArcadeRun.Levels[d], 54, on ? TileInk : Color.white, TextAnchor.MiddleCenter, !on);
                });
                if (press) { storyLevel = i; PlayerPrefs.SetInt(StoryLevelKey, i); HubSfx("menu_select"); }
            }

            // the wire: along the top of each row, gold as far as the light has got
            for (int i = 0; i < n; i++)
            {
                var a = Lamp(i);
                bool on = i < done;
                if (i % 5 < 4 && i + 1 < n) Wire(a, Lamp(i + 1), i + 1 <= done);
                if (i == 4 && n > 5)
                {
                    var b = Lamp(5);
                    float mid = StoryCard(0).yMax + 52;
                    Wire(a, new Vector2(1872, a.y), done > 4);
                    HTex(new Rect(1872, a.y - 3, 6, mid - a.y + 3), Tex(Color.white), WireCol(done > 4));
                    Wire(new Vector2(40, mid), new Vector2(1878, mid), done > 4);
                    HTex(new Rect(40, mid - 3, 6, b.y - mid + 6), Tex(Color.white), WireCol(done > 4));
                    Wire(new Vector2(40, b.y), b, done > 4);
                }
            }
            for (int i = 0; i < n; i++) if (StoryCardAt(i, done, t, calm) && StoryLost == false) { HubSfx("menu_select"); StoryStart(i); return; }
            for (int i = 0; i < n; i++)
            {
                var a = Lamp(i);
                bool on = i < done;
                float pop = i == storyLit && !calm ? 1 + 0.9f * Mathf.Pow(1 - Mathf.Clamp01((t - 0.35f) / 0.45f), 2) : 1;
                if (i == storyLit && t < 0.35f) on = false;
                if (on) HTex(new Rect(a.x - 60 * pop, a.y - 60 * pop, 120 * pop, 120 * pop), GlowDot(), new Color(1, 0.80f, 0.3f, 0.75f));
                Circle(a, 17 * pop, Hex("#07162C"));
                Circle(a, 13 * pop, on ? Hex("#FFF1C0") : Hex("#33425E"));
            }
            if (storyLit >= 0 && t > 0.35f && talkHeard >= 0) { talkHeard = -1; HubSfx("unlock"); }
            if (hubFocus == null) hubFocus = "sc" + Mathf.Min(done, n - 1);
            if (StoryLost) DrawStoryLost();
        }

        static Vector2 Lamp(int i) { var r = StoryCard(i); return new Vector2(r.center.x, r.y - 34); }
        static Color WireCol(bool on) => on ? new Color(1f, 0.78f, 0.24f) : new Color(0.16f, 0.22f, 0.34f);
        static void Wire(Vector2 a, Vector2 b, bool on) => HTex(new Rect(a.x, a.y - 3, b.x - a.x, 6), Tex(Color.white), WireCol(on));

        static Texture2D glowDot;
        static Texture2D GlowDot()
        {
            if (glowDot != null) return glowDot;
            const int n = 64;
            glowDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    glowDot.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1).magnitude), 2)));
            glowDot.Apply();
            return glowDot;
        }

        // A chapter's card. True: pressed, and open.
        bool StoryCardAt(int i, int done, float t, bool calm)
        {
            var c = Story.Chapters[i];
            string id = "sc" + i;
            var r = StoryCard(i);
            bool open = i <= done, press = HubItem(id, r);
            float f = LFocusAmt(id), inn = calm ? 1 : EaseOutCubic(Mathf.Clamp01((t - i * 0.03f) / 0.25f));
            var was = GUI.color;
            GUI.color = new Color(1, 1, 1, inn);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.05f, f) * HubSquish(id), () =>
            {
                Slant(new Rect(r.x + 8, r.y + 10, r.width, r.height), TileLean, new Color(0, 0.02f, 0.08f, 0.5f));
                Slant(Grow(r, Mathf.Lerp(2, 6, f)), TileLean, i == done ? LAmber : Color.Lerp(open ? A(LCyan, 0.8f) : Hex("#26344F"), Color.white, f));
                Slant(r, TileLean, Hex("#07162C"));
                var pic = StoryShot(c.stage, false);
                Skewed(r, TileLean, () =>
                {
                    if (pic != null && Event.current.type == EventType.Repaint)
                    {
                        var k = GUI.color;
                        GUI.color = k * (open ? new Color(0.85f, 0.87f, 0.92f) : new Color(0.10f, 0.13f, 0.22f));
                        GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, r.width, r.height - 58), pic, new Rect(0.13f, 0.1f, 0.74f, 0.76f));
                        GUI.color = k;
                    }
                });
                if (open)
                {
                    // you on the left, whoever's against you on the right
                    float foot = r.yMax - 58;
                    var foe = c.seats.Find(s => s.team == 1);
                    StoryFace(foe.charId, foe.copy, new Rect(r.xMax - 176, foot - 152, 152, 152), true);
                    StoryFace(c.You, false, new Rect(r.x + 20, foot - 168, 168, 168), false);
                }
                else Padlock(new Vector2(r.center.x, r.y + 100), 34, Hex("#5E7196"));
                var band = new Rect(r.x - (r.height - 58) / 2 * TileLean, r.yMax - 58, r.width, 58);
                Slant(band, TileLean, Color.Lerp(i == done ? LAmber : Hex("#0D2547"), LAmber, f));
                bool gold = f > 0.5f || i == done;
                FitText(new Rect(band.x + 20, band.y, 46, band.height), (i + 1).ToString(), 46, gold ? TileInk : LAmber, TextAnchor.MiddleLeft, !gold);
                FitText(new Rect(band.x + 66, band.y, band.width - 84, band.height), open ? c.name : "LOCKED", 40, gold ? TileInk : open ? Color.white : HSilver, TextAnchor.MiddleLeft, !gold);
            });
            GUI.color = was;
            if (!press) return false;
            if (!open) HubSfx("error", 0.6f);
            return open;
        }

        // A padlock: its ring, then its body with a keyhole.
        void Padlock(Vector2 c, float s, Color col)
        {
            Circle(c - new Vector2(0, s * 0.45f), s * 0.72f, col);
            Circle(c - new Vector2(0, s * 0.45f), s * 0.46f, Hex("#0A1428"));
            HTex(new Rect(c.x - s, c.y - s * 0.3f, s * 2, s * 1.5f), Tex(Color.white), col);
            Circle(c + new Vector2(0, s * 0.35f), s * 0.24f, Hex("#07162C"));
            HTex(new Rect(c.x - s * 0.1f, c.y + s * 0.35f, s * 0.2f, s * 0.5f), Tex(Color.white), Hex("#07162C"));
        }

        void StoryFace(string who, bool copy, Rect r, bool flip)
        {
            var pic = CopyLook(HubPortrait(who), copy);
            if (pic != null && Event.current.type == EventType.Repaint) GUI.DrawTextureWithTexCoords(r, pic, flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1), true);
        }

        static Texture2D CopyLook(Texture2D pic, bool copy) => copy && pic != null ? View.SkinTable.Get(View.SkinTable.Static).Picture(pic) : pic;

        void DrawStoryLost()
        {
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), new Color(0.01f, 0.03f, 0.08f, 0.66f));
            var r = new Rect(480, 350, 960, 380);
            float k = game.reducedMotion ? 1 : EaseOutBack(Mathf.Clamp01((Time.unscaledTime - storyAt) / 0.28f));
            ScaledAbout(r.center, Mathf.Lerp(0.9f, 1, k), () =>
            {
                Slant(new Rect(r.x + 14, r.y + 16, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.5f));
                Slant(Grow(r, 4), CardLean, HCoral);
                Slant(r, CardLean, Hex("#081A33"));
                HText(new Rect(r.x, r.y + 34, r.width, 140), "DEFEATED", 128, Color.white);
            });
            if (BigButton("modalAgain", new Rect(r.x + 60, r.y + 204, 540, 124), "TRY AGAIN", true, 72)) { var again = story.at; story = null; StoryStart(again); talk = null; StoryFight(); }
            else if (BigButton("modalStop", new Rect(r.x + 640, r.y + 204, 260, 124), "BACK", false, 72)) { HubSfx("menu_back", 0.6f); story = null; StoryView(); }
        }

        // ---------------------------------------------------------------- the talks

        // Which side somebody stands on: yours on the left (and, with nobody else there, only theirs on the right).
        bool OnLeft(string who, bool copy)
        {
            if (copy) return false;
            var s = story.seats.Find(x => x.charId == who && !x.copy);
            if (s != null) return s.team == 0 && !(s != story.seats[0] && !TalkHasOther());
            // somebody only passing by: across from you, or beside you when a copy's there
            return false;
        }

        // Is there anyone across from you besides who's on your side?
        bool TalkHasOther() => talk.Exists(l => l.copy || !story.seats.Exists(x => x.charId == l.who && !x.copy && x.team == 0));

        void DrawTalk()
        {
            float now = Time.unscaledTime, t = now - storyAt, since = now - talkSince;
            bool calm = game.reducedMotion;
            var line = talk[talkAt];
            var c = story.chapter;
            // where it happens, dark round the edges
            var shot = StoryShot(c.stage, true);
            float zoom = calm ? 1.04f : 1.04f + 0.03f * Mathf.Clamp01(t / 20);
            if (shot != null) HTex(new Rect(960 - 960 * zoom, 540 - 540 * zoom, 1920 * zoom, 1080 * zoom), shot, talkAfter ? new Color(0.72f, 0.74f, 0.80f) : new Color(0.46f, 0.50f, 0.64f), ScaleMode.ScaleAndCrop);
            HTex(new Rect(-960, 620, 3840, 1000), Fade(), new Color(0.01f, 0.03f, 0.08f, 0.95f));

            // the last one heard on each side
            StoryLine left = null, right = null;
            for (int i = 0; i <= talkAt; i++) if (OnLeft(talk[i].who, talk[i].copy)) left = talk[i]; else right = talk[i];
            if (left == null) left = talk.Find(l => OnLeft(l.who, l.copy));
            if (right == null) right = talk.Find(l => !OnLeft(l.who, l.copy));
            float inn = calm ? 1 : EaseOutCubic(Mathf.Clamp01(t / 0.35f));
            Speaker(left, line == left || left != null && left.who == line.who && left.copy == line.copy, false, inn, since, calm);
            Speaker(right, line == right || right != null && right.who == line.who && right.copy == line.copy, true, inn, since, calm);

            if (talkAt == 0 && !talkAfter)
            {
                var head = new Rect(70, 52, 760, 104);
                Slant(Grow(head, 3), CardLean, LCyan);
                Slant(head, CardLean, Hex("#081A33"));
                var no = new Rect(head.x, head.y, 124, head.height);
                Slant(no, CardLean, LAmber);
                HText(no, (story.at + 1).ToString(), 80, TileInk, TextAnchor.MiddleCenter, false);
                FitText(new Rect(head.x + 160, head.y, head.width - 196, head.height), c.name, 80, Color.white, TextAnchor.MiddleLeft);
            }

            // the words
            var plate = new Rect(210, 794, 1500, 206);
            bool here = OnLeft(line.who, line.copy);
            var col = line.copy ? Hex("#B45CFF") : FighterMarks("bcsn", line.who, LCobalt).stripe;
            Slant(new Rect(plate.x + 12, plate.y + 14, plate.width, plate.height), CardLean, new Color(0, 0.02f, 0.08f, 0.5f));
            Slant(Grow(plate, 3), CardLean, line.copy ? col : LCyan);
            Slant(plate, CardLean, Hex("#07162C"));
            string name = (line.copy ? "STATIC " : "") + FighterName(line.who).ToUpperInvariant();
            float nw = Mathf.Max(260, TextWidth(name, 52) + 90);
            var tag = new Rect(here ? plate.x + 44 : plate.xMax - 44 - nw, plate.y - 44, nw, 72);
            Slant(Grow(tag, 3), CardLean, Hex("#07162C"));
            Slant(tag, CardLean, col);
            HText(tag, name, 52, Color.white);
            int shown = calm ? line.words.Length : Mathf.Min(line.words.Length, Mathf.FloorToInt(since * 62));
            var ink = line.copy ? Hex("#E3C8FF") : Color.white;
            // (the rest is there, unseen: the words never jump to a new row as they come)
            HBody(new Rect(plate.x + 74, plate.y + 38, plate.width - 148, plate.height - 50), line.words.Substring(0, shown) + "<color=#00000000>" + line.words.Substring(shown) + "</color>", 46, ink);
            bool whole = shown >= line.words.Length;
            if (whole && (calm || Mathf.Repeat(now, 0.9f) < 0.6f))
                KeyLine(new Rect(plate.xMax - 190, plate.yMax - 58, 130, 44), 36, UsePadGlyphs ? hintPad : null, LAmber, ("A", ""));
            if (HubItem("talk", new Rect(0, 0, HW, HH - 100)))
            {
                if (!whole) talkSince = -999;
                else { HubSfx("menu_move"); if (talkAt < talk.Count - 1) { talkAt++; talkSince = now; } else TalkOver(); }
            }
        }

        static Texture2D fadeUp;
        static Texture2D Fade()
        {
            if (fadeUp != null) return fadeUp;
            fadeUp = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 32; y++) fadeUp.SetPixel(0, y, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, Mathf.Clamp01((y - 16) / 15f))));
            fadeUp.Apply();
            return fadeUp;
        }

        // Somebody in the talk, on their side: lit and a step forward while they speak. A copy: torn into strips that slip.
        void Speaker(StoryLine who, bool talking, bool right, float inn, float since, bool calm)
        {
            if (who == null || Event.current.type != EventType.Repaint) return;
            var pic = CopyLook(Kit("characters/" + KitId(who.who) + "-full.png"), who.copy);
            if (pic == null) return;
            float step = talking ? calm ? 1 : EaseOutCubic(Mathf.Clamp01(since / 0.18f)) : 0;
            float h = 820 * Mathf.Lerp(0.95f, 1, step), w = h * pic.width / pic.height;
            var at = new Vector2((right ? 1420 - 46 * step + 500 * (1 - inn) : 500 + 46 * step - 500 * (1 - inn)), 950 - 14 * step * (calm ? 0 : Mathf.Sin(Mathf.Clamp01(since / 0.22f) * Mathf.PI)));
            var was = GUI.color;
            GUI.color = was * Color.Lerp(new Color(0.34f, 0.38f, 0.52f), Color.white, step);
            const int strips = 24;
            float beat = Mathf.Floor(Time.unscaledTime * 14);
            for (int i = 0; i < (who.copy && !calm ? strips : 1); i++)
            {
                int n = who.copy && !calm ? strips : 1;
                float slip = 0;
                if (n > 1 && Mathf.PerlinNoise(i * 0.37f + beat * 7.1f, beat * 0.53f) > 0.66f) slip = (Mathf.PerlinNoise(beat * 3.3f, i * 1.7f) - 0.5f) * 90;
                float y0 = i / (float)n, sh = 1f / n;
                GUI.DrawTextureWithTexCoords(new Rect(at.x - w / 2 + slip, at.y - h + h * y0, w, h * sh + 0.5f), pic, new Rect(right ? 1 : 0, 1 - y0 - sh, right ? -1 : 1, sh), true);
            }
            GUI.color = was;
        }
    }
}
