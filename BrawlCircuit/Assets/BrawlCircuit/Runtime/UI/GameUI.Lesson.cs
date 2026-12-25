// =============================================================================
// GameUI.Lesson.cs - the first lesson's screen (its rules: Sim/Modes/FirstLesson.cs): one thing to do at a time on a plate under
// the clock, with the player's own buttons for it, how far along it is, and a gold flash when it's done. It is offered once, the
// first time the main menu opens, and is always there in GAME MODES as HOW TO PLAY.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const string LessonPref = "bc.lessonOffered";
        bool? lessonOffer; // (read once)

        public static bool noOffer; // (the picture tools: never)
        bool LessonOffer => !noOffer && screen == Screen.HubMain && !hubTitle && (lessonOffer ??= PlayerPrefs.GetInt(LessonPref, 0) == 0);

        void LessonAnswered()
        {
            lessonOffer = false;
            PlayerPrefs.SetInt(LessonPref, 1);
            PlayerPrefs.Save();
        }

        // The card over the main menu.
        void DrawLessonOffer()
        {
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), new Color(0.01f, 0.03f, 0.08f, 0.72f));
            var r = new Rect(470, 330, 980, 400);
            Slant(new Rect(r.x + 14, r.y + 16, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.5f));
            Slant(Grow(r, 4), CardLean, LCyan);
            Slant(r, CardLean, Hex("#081A33"));
            HText(new Rect(r.x, r.y + 30, r.width, 150), "FIRST TIME HERE?", 118, Color.white);
            bool Button(string id, Rect b, string s, bool gold)
            {
                bool press = HubItem(id, b);
                float f = LFocusAmt(id);
                ScaledAbout(b.center, Mathf.Lerp(1, 1.03f, f) * HubSquish(id), () =>
                {
                    Slant(Grow(b, Mathf.Lerp(2, 6, f)), CardLean, Color.Lerp(A(LCyan, 0.7f), Color.white, f));
                    Slant(b, CardLean, gold ? LAmber : Color.Lerp(Hex("#0D2547"), Hex("#134382"), f));
                    FitText(Inset(b, 0.06f, 0.1f), s, 66, gold ? TileInk : Color.white, TextAnchor.MiddleCenter, !gold);
                });
                return press;
            }
            if (Button("modalLearn", new Rect(r.x + 60, r.y + 220, 540, 120), "LEARN TO PLAY", true)) { LessonAnswered(); HubSfx("menu_select"); StartLesson(); }
            if (Button("modalSkip", new Rect(r.x + 640, r.y + 220, 270, 120), "SKIP", false)) { LessonAnswered(); HubSfx("menu_back", 0.6f); }
        }

        void StartLesson()
        {
            string you = HomeFighter() ?? "darwin", foe = you == "kaiser" ? "darwin" : "kaiser";
            string control = hubLastKeys || hubLastPad == null || !hubLastPad.added ? "kbA" : "pad:" + hubLastPad.deviceId;
            lessonOverAt = -1;
            game.StartRun(new FirstLesson(), "proving", true, new PlayerSetup { charId = you, control = control, skin = CustomAlt(you) },
                          new PlayerSetup { charId = foe, control = "cpu", cpuLevel = 0, team = 1 });
        }

        // The pause menu's SKIP THIS STEP.
        public void SkipLesson()
        {
            if (game.run is FirstLesson l && game.world != null) l.Skip(game.world);
            game.paused = false;
        }

        static string LessonTitle(string step) => step switch
        {
            "move" => "RUN AROUND",
            "jump" => "JUMP, THEN JUMP AGAIN IN THE AIR",
            "attack" => "HIT THE DUMMY 3 TIMES",
            "smash" => "LAND A SMASH ATTACK",
            "special" => "USE 2 SPECIAL MOVES",
            "shield" => "HOLD YOUR SHIELD",
            "dodge" => "DODGE",
            "grab" => "GRAB THE DUMMY AND THROW IT",
            "recover" => "GET BACK TO THE STAGE",
            "super" => "UNLEASH A SUPER",
            "ko" => "KNOCK THE DUMMY OFF THE STAGE",
            _ => "",
        };

        // What to press for a step, on their own controller or keys.
        List<object> LessonKeys(string step, Buttons b)
        {
            var l = new List<object>();
            bool pad = b.pad != null;
            string fam = pad ? FamilyOf(b.pad) : null;
            KeyArt K(ActionId a) => ActionKey(b, a);
            KeyArt Stick(string id, string text) => new KeyArt { tex = Glyph(id, fam), text = text };
            void Smash()
            {
                if (pad && !string.IsNullOrEmpty(Controllers.MapFor(b.pad).cstick)) l.Add(Stick("rs", "R STICK"));
                else if (!pad && b.keys.cRight.Length > 0) { l.Add(new KeyArt { text = KeyName(b.keys.cLeft[0]) }); l.Add("OR"); l.Add(new KeyArt { text = KeyName(b.keys.cRight[0]) }); }
                else { l.Add("FLICK"); l.Add(DirKey(b, 's')); l.Add("+"); l.Add(K(ActionId.Attack)); }
            }
            switch (step)
            {
                case "move": if (pad) l.Add(Stick("ls", "L STICK")); else { l.Add(DirKey(b, 'b')); l.Add(DirKey(b, 's')); } break;
                case "jump": l.Add(K(ActionId.Jump)); l.Add("THEN"); l.Add(K(ActionId.Jump)); break;
                case "attack": l.Add(K(ActionId.Attack)); break;
                case "smash": case "ko": Smash(); break;
                case "special": l.Add(K(ActionId.Special)); l.Add("WITH ANY DIRECTION"); break;
                case "shield": l.Add("HOLD"); l.Add(K(ActionId.Shield)); break;
                case "dodge": l.Add(K(ActionId.Shield)); l.Add("+"); l.Add(DirKey(b, 'b')); l.Add("OR"); l.Add(DirKey(b, 's')); break;
                case "grab": l.Add(K(ActionId.Grab)); l.Add("THEN"); l.Add(DirKey(b, 's')); break;
                case "recover": l.Add(K(ActionId.Jump)); l.Add("THEN"); l.Add(DirKey(b, 'u')); l.Add("+"); l.Add(K(ActionId.Special)); break;
                case "super": SuperKeys(b, l); break;
            }
            return l;
        }

        float KeysWidth(float h, List<object> keys)
        {
            float x = 0;
            foreach (var o in keys)
                if (o is string s) x += TextWidth(s, Mathf.RoundToInt(h * 0.6f)) + 8;
                else { var k = (KeyArt)o; x += (k.tex == null && k.text != null && k.text.StartsWith("dir") ? h : KeyWidth(k, h)) + 6; }
            return x;
        }

        int lessonShown = -1, lessonSaid = -1; // the step on the plate, and the last one cheered
        float lessonAt, lessonOverAt = -1;

        // A mode's own HUD, over the match.
        void DrawRunHud(SimWorld world)
        {
            if (Event.current.type != EventType.Repaint) return;
            var keep = GUI.matrix;
            HubCanvas();
            TrackInputDevice();
            if (game.run is FirstLesson l) DrawLesson(l, world);
            else if (HomeRunNow is HomeRun hr) DrawHomeRun(hr, world); // (GameUI.Arcade.cs)
            else if (game.run?.Line != null) DrawBoss(game.run, world);
            GUI.matrix = keep;
        }

        void DrawLesson(FirstLesson l, SimWorld world)
        {
            float now = Time.unscaledTime;
            if (l.Over)
            {
                if (lessonOverAt < 0) { lessonOverAt = now; HubSfx("unlock"); }
                float t = now - lessonOverAt, k = game.reducedMotion ? 1 : EaseOutBack(Mathf.Clamp01(t / 0.35f));
                var o = new Rect(960 - 620 * k, 400, 1240 * k, 190);
                Slant(Grow(o, 5), CardLean, Color.white);
                Slant(o, CardLean, LAmber);
                if (k > 0.6f) HText(o, "YOU'RE READY TO BRAWL!", 124, TileInk, TextAnchor.MiddleCenter, false);
                if (t > 2.6f) game.QuitToMenu();
                return;
            }
            if (lessonShown != l.step) { lessonShown = l.step; lessonAt = now; }
            bool done = l.praise > 0;
            if (done && lessonSaid != l.step) { lessonSaid = l.step; HubSfx("pick_ready"); }
            if (!done && lessonSaid == l.step) lessonSaid = -1;
            float inn = game.reducedMotion ? 1 : EaseOutCubic(Mathf.Clamp01((now - lessonAt) / 0.28f));

            var keys = LessonKeys(l.Step, ButtonsOf(game.players[0].control));
            string title = done ? "NICE!" : LessonTitle(l.Step);
            var r = new Rect(410 - 60 * (1 - inn), 118, 1100, 178);
            var c = GUI.color;
            GUI.color = new Color(1, 1, 1, inn);
            Slant(new Rect(r.x + 10, r.y + 12, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.45f));
            Slant(Grow(r, 3), CardLean, done ? Color.white : LCyan);
            Slant(r, CardLean, done ? LAmber : A(Hex("#081A33"), 0.94f));
            var n = new Rect(r.x, r.y, 150, r.height);
            Slant(n, CardLean, done ? Color.white : LAmber);
            HText(new Rect(n.x, n.y + 14, n.width, 100), (l.step + 1).ToString(), 110, TileInk, TextAnchor.MiddleCenter, false);
            HText(new Rect(n.x, n.y + 110, n.width, 50), "OF " + FirstLesson.Steps.Length, 40, TileInk, TextAnchor.MiddleCenter, false);
            float tx = r.x + 190;
            if (done)
            {
                HText(new Rect(tx, r.y, r.width - 230, r.height), title, 120, TileInk, TextAnchor.MiddleCenter, false);
                GUI.color = c;
                return;
            }
            FitText(new Rect(tx, r.y + 14, r.width - 230, 74), title, 68, Color.white, TextAnchor.MiddleLeft);
            DrawKeys(tx, r.y + 124, 62, keys);
            // how far along: pips for a count, a bar for a hold
            if (l.Need > 1 && l.Need <= 5)
                for (int i = 0; i < l.Need; i++)
                {
                    var p = new Rect(r.xMax - 60 - (l.Need - i) * 52, r.y + 106, 40, 36);
                    Slant(Grow(p, 2), CardLean, A(LCyan, 0.8f));
                    Slant(p, CardLean, i < l.count ? LAmber : Hex("#0D2547"));
                }
            else if (l.Need > 5)
            {
                var b = new Rect(r.xMax - 330, r.y + 110, 260, 28);
                Slant(Grow(b, 2), CardLean, A(LCyan, 0.8f));
                Slant(b, CardLean, Hex("#0D2547"));
                Slant(new Rect(b.x, b.y, b.width * l.count / l.Need, b.height), CardLean, LAmber);
            }
            // past it, when it won't come
            if (now - lessonAt > 20) KeyLine(new Rect(r.x, r.yMax + 10, r.width, 44), 32, ButtonsOf(game.players[0].control).pad, Color.white, ("start", "PAUSE TO SKIP"));
            GUI.color = c;
        }
    }
}
