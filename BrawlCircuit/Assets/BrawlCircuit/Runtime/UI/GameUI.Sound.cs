// =============================================================================
// GameUI.Sound.cs - the Sound screen (SOUND on the fighter select): music on /
// off, music volume, effects volume, hit sounds volume (the combat sounds:
// impacts, swings, shield hits; on top of the effects volume), voices volume
// (the fighters' spoken lines, also on top of the effects volume), crowd volume
// (the audience's cheers, applause and gasps, on top of the effects volume), and the
// playlist: play any song now and
// pick which songs are in the cycle. All saved between runs (GameLoop.ApplySound).
// The playlist shows five songs a page (◀ PAGE n / m ▶ under them); VIEW ALL
// opens every song at once; SHUFFLE plays the cycle in a random order.
//
//   * Mouse: click ON / OFF, the - / + buttons, or click / drag along a bar;
//     a song's PLAY button plays it, its ON / OFF button puts it in or out of
//     the cycle; the arrows under the list (or the wheel) flip the pages.
//   * Controllers and keys: up / down picks a row (the page follows), left /
//     right changes it (hold to keep going), A / Enter switches the music or
//     plays the song, left / right on a song puts it in or out of the cycle,
//     L / R (Q / E) flip the page, X / Y (V) view all, - / Select (R) shuffle,
//     B / Esc goes back.
//
// The pause menu has the same settings (DrawPauseSound), and its SONGS button
// opens the playlist mid-match (DrawPauseSongs).
// =============================================================================
using BrawlCircuit.GameInput;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const int SoundRows = 6; // music on/off, music volume, effects volume, hit sounds volume, voices volume, crowd volume; then one row per song
        int soundRow, soundPage;
        const int SongsPerPage = 5;
        bool allSongs; // VIEW ALL: every song in one list (B / Esc / BACK closes it)
        int SongPages => Mathf.Max(1, (SongCount + SongsPerPage - 1) / SongsPerPage);
        int SongCount => game.music?.Tracks.Count ?? 0;
        Vector2Int navHeld;
        float navNext;

        // Directions from keys and pads: once when pushed, then repeating while held.
        Vector2Int MenuNav()
        {
            var kb = Keyboard.current;
            Vector2 v = Vector2.zero;
            foreach (var d in Controllers.Pads())
            {
                var st = Controllers.PollMenu(d).stick;
                if (st.sqrMagnitude > v.sqrMagnitude) v = st;
            }
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) v.y = 1;
                else if (kb.downArrowKey.isPressed || kb.sKey.isPressed) v.y = -1;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) v.x = -1;
                else if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) v.x = 1;
            }
            var dir = new Vector2Int(Mathf.Abs(v.x) > 0.6f ? (int)Mathf.Sign(v.x) : 0, Mathf.Abs(v.y) > 0.6f ? (int)Mathf.Sign(v.y) : 0);
            if (dir == Vector2Int.zero || dir != navHeld)
            {
                navHeld = dir;
                navNext = Time.unscaledTime + 0.35f;
                return dir;
            }
            if (Time.unscaledTime < navNext) return Vector2Int.zero;
            navNext = Time.unscaledTime + 0.08f;
            return dir;
        }

        void TickSound()
        {
            var kb = Keyboard.current;
            bool back = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool confirm = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            bool viewAll = kb != null && kb.vKey.wasPressedThisFrame;
            bool shuffle = kb != null && kb.rKey.wasPressedThisFrame;
            int flip = kb != null ? (kb.qKey.wasPressedThisFrame ? -1 : kb.eKey.wasPressedThisFrame ? 1 : 0) : 0;
            foreach (var d in Controllers.Pads())
            {
                var mi = Controllers.PollMenu(d);
                back |= mi.back;
                confirm |= mi.confirm;
                viewAll |= mi.add;
                shuffle |= mi.remove;
                if (mi.stagePrev) flip = -1;
                if (mi.stageNext) flip = 1;
            }
            if (shuffle) SetShuffle(!game.shuffle);
            if (allSongs)
            {
                // the full list: up / down through every song, A plays, left / right in / out of the cycle
                if (back || viewAll) { allSongs = false; return; }
                var an = MenuNav();
                int sn = SongCount;
                if (sn == 0) return;
                int at = Mathf.Clamp(soundRow - SoundRows, 0, sn - 1);
                if (an.y != 0) at = (at - an.y + sn) % sn;
                soundRow = SoundRows + at;
                if (confirm) PlaySong(at);
                else if (an.x != 0) ToggleSong(at);
                return;
            }
            if (back) { screen = settingsBack; return; }
            if (viewAll) { OpenAllSongs(); return; }
            if (flip != 0) FlipSongPage(flip);
            var nav = MenuNav();
            int rows = SoundRows + SongCount;
            if (nav.y != 0) soundRow = (soundRow - nav.y + rows) % rows;
            if (soundRow >= SoundRows)
            {
                if (confirm) PlaySong(soundRow - SoundRows);
                else if (nav.x != 0) ToggleSong(soundRow - SoundRows);
            }
            else if (soundRow == 0 && (confirm || nav.x != 0)) SetMusic(!game.musicOn);
            else if (nav.x != 0) Nudge(soundRow - 1, nav.x * 0.05f);
        }

        // The playlist's page: shows songs page*5 .. +4. On a song row, the cursor moves to the new page's first song.
        void FlipSongPage(int by)
        {
            soundPage = (soundPage + by + SongPages) % SongPages;
            if (soundRow >= SoundRows) soundRow = SoundRows + soundPage * SongsPerPage;
        }

        void OpenAllSongs()
        {
            allSongs = true;
            if (soundRow < SoundRows) soundRow = SoundRows + Mathf.Max(0, game.music?.Current ?? 0);
        }

        // Plays song i now (switching the music on if it was off).
        void PlaySong(int i)
        {
            if (game.music == null) return;
            if (!game.musicOn) SetMusic(true);
            game.music.Play(i);
        }

        // Puts song i in or out of the cycle.
        void ToggleSong(int i)
        {
            if (game.music == null) return;
            game.music.SetInCycle(i, !game.music.InCycle(i));
            game.ApplySound();
        }

        void SetShuffle(bool on)
        {
            game.shuffle = on;
            game.ApplySound();
        }

        void SetMusic(bool on)
        {
            game.musicOn = on;
            game.ApplySound();
        }

        // The volumes: 0 music, 1 effects, 2 hit sounds, 3 voices, 4 the crowd.
        float Volume(int which) => which == 0 ? game.musicVolume : which == 1 ? game.sfxVolume : which == 2 ? game.hitVolume : which == 3 ? game.voiceVolume : game.crowdVolume;

        void SetVolume(int which, float v)
        {
            if (which == 0) game.musicVolume = v;
            else if (which == 1) game.sfxVolume = v;
            else if (which == 2) game.hitVolume = v;
            else if (which == 3) game.voiceVolume = v;
            else game.crowdVolume = v;
        }

        // Change a volume by a step, landing on whole 5% steps.
        void Nudge(int which, float by)
        {
            SetVolume(which, Mathf.Clamp01(Mathf.Round((Volume(which) + by) * 20) / 20));
            game.ApplySound();
        }

        // Two panels: the levels on the left (MUSIC ON / OFF in the gold banner, then a slider per volume) and the
        // playlist on the right; the controller's row tinted violet with a cyan edge, levels in gold.
        void DrawSound(float w, float h)
        {
            if (allSongs) { DrawAllSongs(w, h); return; }
            SysStyles();
            Title(new Vector2(28, 10), "SOUND");
            if (GUI.Button(new Rect(w - 210, 14, 184, 40), "◄  BACK", button)) screen = settingsBack;
            soundHint ??= new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };

            float pw = Mathf.Min(1180, w - 56), px = (w - pw) / 2, y0 = 84;
            float lw = Mathf.Round(pw * 0.42f), rw = pw - lw - 16, rx = px + lw + 16;
            const float pad = 16, vr = 62; // a volume row
            float ph = pad + 50 + 12 + (SoundRows - 1) * (vr + 6) - 6 + pad;

            // the levels
            SysPanel(new Rect(px, y0, lw, ph));
            var mrow = new Rect(px + pad, y0 + pad, lw - pad * 2, 50);
            SoundRowFrame(mrow, 0, true);
            GUI.Label(new Rect(mrow.x + 16, mrow.y, 160, mrow.height), "MUSIC", sysName);
            if (GUI.Button(new Rect(mrow.xMax - 212, mrow.y + 9, 96, 32), "ON", game.musicOn ? buttonOn : button)) SetMusic(true);
            if (GUI.Button(new Rect(mrow.xMax - 108, mrow.y + 9, 96, 32), "OFF", game.musicOn ? button : buttonOn)) SetMusic(false);
            string[] names = { "MUSIC VOLUME", "EFFECTS", "HIT SOUNDS", "VOICES", "CROWD" };
            for (int i = 1; i < SoundRows; i++)
            {
                var row = new Rect(px + pad, mrow.yMax + 12 + (i - 1) * (vr + 6), lw - pad * 2, vr);
                SoundRowFrame(row, i);
                VolumeControl(row, i - 1, names[i - 1]);
            }

            // The playlist, five songs a page, the one playing marked; PLAY plays it now, ON / OFF puts it in the cycle.
            var music = game.music;
            int n = SongCount, pages = SongPages;
            const float rh = 50;
            var panel = new Rect(rx, y0, rw, ph);
            SysPanel(panel);
            GUI.Label(new Rect(rx + pad + 4, y0 + pad, 200, 32), "PLAYLIST", sysName);
            if (GUI.Button(new Rect(rx + rw - pad - 120, y0 + pad, 120, 32), "VIEW ALL", button)) OpenAllSongs();
            if (GUI.Button(new Rect(rx + rw - pad - 250, y0 + pad, 122, 32), "SHUFFLE", game.shuffle ? buttonOn : button)) SetShuffle(!game.shuffle);
            // the page follows the controller's song; the wheel flips pages
            int sel = soundRow - SoundRows;
            if (sel >= 0) soundPage = sel / SongsPerPage;
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && panel.Contains(e.mousePosition))
            {
                FlipSongPage(e.delta.y > 0 ? 1 : -1);
                e.Use();
            }
            soundPage = Mathf.Clamp(soundPage, 0, pages - 1);
            float sy = y0 + pad + 44;
            if (n == 0) GUI.Label(new Rect(rx, sy + 20, rw, 24), "No songs (StreamingAssets/music/playlist.json)", soundHint);
            for (int k = 0; k < SongsPerPage && soundPage * SongsPerPage + k < n; k++)
            {
                int i = soundPage * SongsPerPage + k;
                var t = music.Tracks[i];
                bool playing = music.Current == i && game.musicOn, inCycle = music.InCycle(i);
                var row = new Rect(rx + pad, sy + k * (rh + 6), rw - pad * 2, rh);
                SoundRowFrame(row, SoundRows + i);
                if (GUI.Button(new Rect(row.x + 8, row.y + 9, 88, row.height - 18), playing ? "♪ NOW" : "► PLAY", playing ? buttonOn : button)) { soundRow = SoundRows + i; PlaySong(i); }
                var ts = songTitle ??= new GUIStyle(h2) { fontSize = 15, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
                TextColor(ts, !inCycle ? new Color(Muted.r, Muted.g, Muted.b, 0.6f) : playing ? Sun : Color.white);
                GUI.Label(new Rect(row.x + 108, row.y, row.width - 108 - 150, row.height), (t.title ?? t.file) + (string.IsNullOrEmpty(t.source) ? "" : "  ·  " + t.source), ts);
                if (GUI.Button(new Rect(row.xMax - 140, row.y + 9, 64, row.height - 18), "ON", inCycle ? buttonOn : button) && !inCycle) { soundRow = SoundRows + i; ToggleSong(i); }
                if (GUI.Button(new Rect(row.xMax - 72, row.y + 9, 64, row.height - 18), "OFF", inCycle ? button : buttonOn) && inCycle) { soundRow = SoundRows + i; ToggleSong(i); }
            }
            // the pages: ◀ PAGE n / m ▶ under the songs
            float pgy = panel.yMax - pad - 34;
            if (GUI.Button(new Rect(panel.center.x - 130, pgy, 44, 34), "◄", button)) FlipSongPage(-1);
            GUI.Label(new Rect(panel.center.x - 80, pgy, 160, 34), "PAGE " + (soundPage + 1) + " / " + pages,
                songPage ??= new GUIStyle(h2) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Sun } });
            if (GUI.Button(new Rect(panel.center.x + 86, pgy, 44, 34), "►", button)) FlipSongPage(1);
            Hints(h - 46, w / 2, ("D-PAD", "Row / change"), ("A", "Play / switch"), ("L / R", "Page"), ("X / Y", "All songs"), ("B", "Back"));
        }

        // A row's look on the Sound screen (the controller's cursor tinted violet; the music row the gold banner); a click picks it.
        void SoundRowFrame(Rect row, int i, bool banner = false)
        {
            if (banner && i != soundRow) SysBanner(row);
            else SysRow(row, i, i == soundRow, true);
            if (Event.current.type == EventType.MouseDown && row.Contains(Event.current.mousePosition)) soundRow = i;
        }

        GUIStyle songTitle, songPage, allTitle;

        // VIEW ALL: every song in the game in one list (two columns once there are more than 12), the one playing
        // marked; click a song to play it, its ON / OFF puts it in or out of the cycle. BACK (B / Esc) returns.
        void DrawAllSongs(float w, float h)
        {
            Title(new Vector2(28, 10), "ALL SONGS");
            if (GUI.Button(new Rect(w - 210, 14, 184, 40), "◄  BACK", button)) { allSongs = false; return; }
            soundHint ??= new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            var music = game.music;
            int n = SongCount;
            int cols = n > 12 ? 2 : 1, perCol = Mathf.Max(1, Mathf.CeilToInt(n / (float)cols));
            float pw = cols == 2 ? Mathf.Min(1180, w - 60) : 760, px = (w - pw) / 2, top = 84;
            float rh = Mathf.Min(44, (h - 84 - top - 40) / perCol), cw = (pw - 28 - (cols - 1) * 14) / cols;
            SysStyles();
            SysPanel(new Rect(px, top, pw, perCol * rh + 52));
            GUI.Label(new Rect(px + 30, top + 8, 400, 30), n + (n == 1 ? " SONG" : " SONGS"), sysName);
            if (GUI.Button(new Rect(px + pw - 170, top + 8, 140, 30), "SHUFFLE", game.shuffle ? buttonOn : button)) SetShuffle(!game.shuffle);
            var ts = allTitle ??= new GUIStyle(button) { fontSize = 15, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 8, 0, 0), clipping = TextClipping.Clip };
            for (int i = 0; i < n; i++)
            {
                var t = music.Tracks[i];
                bool playing = music.Current == i && game.musicOn, inCycle = music.InCycle(i);
                var row = new Rect(px + 14 + (i / perCol) * (cw + 14), top + 42 + (i % perCol) * rh, cw, rh - 4);
                SoundRowFrame(row, SoundRows + i);
                string label = (playing ? "♪  " : (i + 1) + ".  ") + (t.title ?? t.file) + (string.IsNullOrEmpty(t.source) ? "" : "  ·  " + t.source);
                var old = GUI.contentColor;
                if (!inCycle) GUI.contentColor = new Color(1, 1, 1, 0.45f); // out of the cycle: faded
                if (GUI.Button(new Rect(row.x + 4, row.y + 2, row.width - 92, row.height - 4), label, playing ? buttonOn : ts)) { soundRow = SoundRows + i; PlaySong(i); }
                GUI.contentColor = old;
                if (GUI.Button(new Rect(row.xMax - 82, row.y + 2, 78, row.height - 4), inCycle ? "ON" : "OFF", inCycle ? buttonOn : button)) { soundRow = SoundRows + i; ToggleSong(i); }
            }
        }
        GUIStyle soundHint, soundPct;

        // NAME ........ NN%  over  [-]  bar  [+]   (click or drag along the bar to set it).
        void VolumeControl(Rect r, int which, string name)
        {
            bool music = which == 0;
            float v = Volume(which);
            GUI.Label(new Rect(r.x + 16, r.y + 4, r.width - 100, 24), name, sysName);
            GUI.Label(new Rect(r.xMax - 86, r.y + 4, 70, 24), Mathf.RoundToInt(v * 100) + "%",
                soundPct ??= new GUIStyle(h2) { fontSize = 16, alignment = TextAnchor.MiddleRight, normal = { textColor = Sun } });
            float by = r.y + 30, bh = r.height - 36;
            if (GUI.Button(new Rect(r.x + 10, by, 34, bh), "−", button)) Nudge(which, -0.05f);
            if (GUI.Button(new Rect(r.xMax - 44, by, 34, bh), "+", button)) Nudge(which, 0.05f);
            var bar = new Rect(r.x + 62, by + bh / 2 - 7, r.width - 124, 14);
            var e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && new Rect(bar.x - 8, by, bar.width + 16, bh).Contains(e.mousePosition))
            {
                float to = Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width);
                SetVolume(which, Mathf.Round(to * 20) / 20);
                game.ApplySound();
                e.Use();
            }
            SysSlider(bar, v, music && !game.musicOn);
        }

        // The same settings in the pause menu (mouse), so they can be changed mid-match.
        // The sound levels on the pause screen: music on / off and the volumes, every button reachable with
        // the controller (it moves the focus to them like the pause buttons above).
        GUIStyle pausePct, pauseLabel;

        void DrawPauseSound(Rect area)
        {
            pausePct ??= new GUIStyle(h2) { fontSize = 18, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            var lab = pauseLabel ??= new GUIStyle(h2) { alignment = TextAnchor.MiddleLeft };
            float y = area.y + 8, rx = area.xMax;
            GUI.Label(new Rect(area.x, y, 150, 36), "MUSIC", lab);
            if (NavButton(new Rect(area.x + 110, y, 70, 36), game.musicOn ? "ON" : "OFF", game.musicOn ? buttonOn : button)) SetMusic(!game.musicOn);
            if (NavButton(new Rect(area.x + 188, y, 104, 36), "SONGS ▸", button)) { pauseSongs = true; navFocus = null; }
            PauseVolume(new Rect(rx - 150, y, 150, 36), 0);
            y += 46;
            // effects and hit sounds side by side
            GUI.Label(new Rect(area.x, y, 100, 36), "EFFECTS", lab);
            PauseVolume(new Rect(area.x + 100, y, 150, 36), 1);
            GUI.Label(new Rect(rx - 150 - 72, y, 72, 36), "HITS", lab);
            PauseVolume(new Rect(rx - 150, y, 150, 36), 2);
            y += 46;
            // the fighters' voice lines and the crowd
            GUI.Label(new Rect(area.x, y, 100, 36), "VOICES", lab);
            PauseVolume(new Rect(area.x + 100, y, 150, 36), 3);
            GUI.Label(new Rect(rx - 150 - 86, y, 86, 36), "CROWD", lab);
            PauseVolume(new Rect(rx - 150, y, 150, 36), 4);
        }

        void PauseVolume(Rect r, int which)
        {
            if (NavButton(new Rect(r.x, r.y, 44, r.height), "−", button)) Nudge(which, -0.1f);
            GUI.Label(new Rect(r.x + 44, r.y, r.width - 88, r.height), Mathf.RoundToInt(Volume(which) * 100) + "%", pausePct);
            if (NavButton(new Rect(r.xMax - 44, r.y, 44, r.height), "+", button)) Nudge(which, 0.1f);
        }
    
        // The playlist on the pause screen (its SONGS button): a song's name plays it now, ON / OFF puts it in or
        // out of the cycle. B (or BACK) goes back to the pause buttons.
        public bool pauseSongs;
        GUIStyle pauseSong;

        void DrawPauseSongs(Rect r)
        {
            Title(new Vector2(r.x + 28, r.y + 14), "SONGS");
            if (NavButton(new Rect(r.xMax - 28 - 150, r.y + 22, 150, 40), "SHUFFLE", game.shuffle ? buttonOn : button)) SetShuffle(!game.shuffle);
            var music = game.music;
            int n = SongCount;
            pauseSong ??= new GUIStyle(button) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 8, 0, 0), clipping = TextClipping.Clip };
            // one column, or two for a long playlist
            int cols = n > 6 ? 2 : 1, perCol = Mathf.CeilToInt(n / (float)cols);
            float top = r.y + 84, rh = Mathf.Min(44, (r.height - 84 - 72) / Mathf.Max(1, perCol));
            float cw = (r.width - 56 - (cols - 1) * 12) / cols;
            for (int i = 0; i < n; i++)
            {
                var t = music.Tracks[i];
                bool playing = music.Current == i && game.musicOn, inCycle = music.InCycle(i);
                float x = r.x + 28 + (i / perCol) * (cw + 12), y = top + (i % perCol) * rh;
                if (NavButton(new Rect(x, y, cw - 78, rh - 6), (playing ? "♪  " : "►  ") + (t.title ?? t.file), playing ? buttonOn : pauseSong)) PlaySong(i);
                if (NavButton(new Rect(x + cw - 72, y, 72, rh - 6), inCycle ? "ON" : "OFF", inCycle ? buttonOn : button)) ToggleSong(i);
            }
            var back = new Rect(r.x + 28, r.yMax - 62, r.width - 56, 46);
            NavDefault(new Rect(r.x + 28, top, cw - 78, rh - 6));
            if (NavButton(back, "◄  BACK", button)) ClosePauseSongs();
        }

        // Back from the pause screen's song list to its buttons (true if it was open).
        public bool ClosePauseSongs()
        {
            if (!pauseSongs) return false;
            pauseSongs = false;
            navFocus = null;
            return true;
        }
    }
}
