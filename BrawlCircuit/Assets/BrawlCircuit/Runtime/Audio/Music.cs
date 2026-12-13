// =============================================================================
// Music.cs - background music. The playlist (StreamingAssets/music/playlist.json)
// plays in order from launch, through menus and matches, and loops back to the
// first song. Tracks are OGG files streamed from disk; the next one loads while
// the current one plays, so songs follow each other without a gap. GameUI shows
// each song's title for a few seconds as it starts (Now / startedAt).
// Players can pick a song to play right now (Play) and leave songs out of the
// cycle (SetInCycle; saved by GameLoop as OffList): the cycle skips them.
// Shuffle plays the cycle in a random order instead: every song in it once,
// then a new order (and never the one that just ended twice in a row).
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.Networking;

namespace BrawlCircuit.Audio
{
    public class Music
    {
        public class Track { public string file, title, source; }

        readonly List<Track> tracks = new List<Track>();
        readonly AudioSource src;
        int current = -1;
        UnityWebRequest loading;
        int loadingIndex = -1, failures;
        AudioClip ready;
        int readyIndex = -1;

        public Track Now => current >= 0 ? tracks[current] : null;
        public IReadOnlyList<Track> Tracks => tracks;
        public int Current => current;
        readonly HashSet<string> off = new HashSet<string>(); // songs left out of the cycle (by file)
        int jump = -1; // a song picked to play now: starts as soon as it has loaded
        public float startedAt = -999; // Time.unscaledTime when the current song began
        bool shuffle;
        readonly List<int> bag = new List<int>(); // shuffle: songs in the cycle not played yet this round
        readonly System.Random rand = new System.Random();

        // Shuffle play (Sound screen / pause menu; saved by GameLoop).
        public bool Shuffle
        {
            get => shuffle;
            set
            {
                if (shuffle == value) return;
                shuffle = value;
                bag.Clear();
                if (current < 0 && jump < 0) { CancelLoad(); DropReady(); } // nothing has played yet: start on a random song too
                Requeue();
            }
        }

        // Player settings (Sound screen / pause menu): off pauses the song where it is and on
        // carries on from there; the volume scales the playlist's own level.
        public bool on = true;
        public float userVolume = 1;
        public float duck = 1; // (a cutscene's silence: GameLoop)
        public float jingleDuck = 1; // (under the results jingle: GameLoop.ResultsJingle)
        float baseVolume = 0.45f;
        bool held;

        public Music(GameObject host)
        {
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0;
            src.priority = 0;
            string dir = Path.Combine(Application.streamingAssetsPath, "music");
            try
            {
                var j = Json.Parse(File.ReadAllText(Path.Combine(dir, "playlist.json")));
                baseVolume = (float)Json.Num(j, "volume", 0.45);
                foreach (var t in Json.Arr(j, "tracks"))
                    tracks.Add(new Track { file = Json.Str(t, "file"), title = Json.Str(t, "title"), source = Json.Str(t, "source") });
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BrawlCircuit] No music: " + e.Message);
            }
            if (tracks.Count > 0) Requeue();
        }

        public bool InCycle(int i) => i >= 0 && i < tracks.Count && !off.Contains(tracks[i].file);

        // Songs left out of the cycle, as "file|file" (saved between runs).
        public string OffList
        {
            get => string.Join("|", off);
            set
            {
                off.Clear();
                foreach (var f in (value ?? "").Split('|')) if (f.Length > 0) off.Add(f);
                Requeue();
            }
        }

        // Puts a song in or out of the cycle. The one playing carries on to its end either way.
        public void SetInCycle(int i, bool on)
        {
            if (i < 0 || i >= tracks.Count) return;
            if (on) off.Remove(tracks[i].file);
            else off.Add(tracks[i].file);
            Requeue();
        }

        // Plays song i now (in the cycle or not), cutting the current one off; the cycle carries on after it.
        public void Play(int i)
        {
            if (i < 0 || i >= tracks.Count) return;
            jump = i;
            failures = 0;
            if (ready != null && readyIndex == i) return;
            if (loading != null && loadingIndex == i) return;
            CancelLoad();
            DropReady();
            Load(i);
        }

        // The next song in the cycle after song i (-1: none are in it). Shuffled: a random one not played yet this round.
        int NextAfter(int i)
        {
            if (shuffle)
            {
                bag.RemoveAll(j => !InCycle(j) || j == i);
                if (bag.Count == 0)
                    for (int j = 0; j < tracks.Count; j++) if (InCycle(j) && j != i) bag.Add(j);
                if (bag.Count == 0) return InCycle(i) ? i : -1; // the only song in the cycle
                int k = rand.Next(bag.Count), pick = bag[k];
                bag.RemoveAt(k);
                return pick;
            }
            for (int k = 1; k <= tracks.Count; k++)
            {
                int j = ((i + k) % tracks.Count + tracks.Count) % tracks.Count;
                if (InCycle(j)) return j;
            }
            return -1;
        }

        // Lines up the right next song after the cycle changed (unless a picked song is on its way).
        void Requeue()
        {
            if (jump >= 0) return;
            int queued = ready != null ? readyIndex : loading != null ? loadingIndex : -1;
            if (shuffle && queued >= 0 && InCycle(queued)) return; // (any song still in the cycle will do)
            int want = NextAfter(current);
            if (want == queued) return;
            CancelLoad();
            DropReady();
            if (want >= 0) Load(want);
        }

        void CancelLoad()
        {
            if (loading == null) return;
            loading.Abort();
            loading.Dispose();
            loading = null;
            loadingIndex = -1;
        }

        void DropReady()
        {
            if (ready != null && ready != src.clip) Object.Destroy(ready);
            ready = null;
            readyIndex = -1;
        }

        void Load(int i)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "music", tracks[i].file);
            loading = UnityWebRequestMultimedia.GetAudioClip(new System.Uri(path).AbsoluteUri, AudioType.OGGVORBIS);
            ((DownloadHandlerAudioClip)loading.downloadHandler).streamAudio = true;
            loading.SendWebRequest();
            loadingIndex = i;
        }

        // Called every frame (also while paused): picks up loaded songs and starts the next
        // one when the current song ends.
        public void Update()
        {
            if (tracks.Count == 0) return;
            if (loading != null && loading.isDone)
            {
                var req = loading;
                loading = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    ready = DownloadHandlerAudioClip.GetContent(req);
                    ready.name = tracks[loadingIndex].title;
                    readyIndex = loadingIndex;
                    failures = 0;
                }
                else
                {
                    Debug.LogWarning("[BrawlCircuit] Song failed to load: " + tracks[loadingIndex].file + " - " + req.error);
                    if (jump == loadingIndex) jump = -1;
                    int next = NextAfter(loadingIndex);
                    if (++failures < tracks.Count && next >= 0) Load(next); // skip it
                }
                req.Dispose();
            }
            // nothing lined up (every song was out of the cycle, then one went back in): get it ready
            if (loading == null && ready == null && failures < tracks.Count && jump < 0)
            {
                int next = NextAfter(current);
                if (next >= 0) Load(next);
            }
            src.volume = baseVolume * userVolume * duck * jingleDuck;
            if (!on)
            {
                if (src.isPlaying) { src.Pause(); held = true; }
                return;
            }
            if (held && jump < 0) { src.UnPause(); held = false; return; }
            held = false;
            bool finished = current < 0 || !src.isPlaying;
            if (ready != null && (finished || readyIndex == jump))
            {
                jump = -1;
                var old = src.clip;
                src.clip = ready;
                src.Play();
                if (old != null && old != ready) Object.Destroy(old);
                current = readyIndex;
                bag.Remove(current);
                ready = null;
                startedAt = Time.unscaledTime;
                int next = NextAfter(current);
                if (next >= 0) Load(next); // get the next song ready
            }
        }
    }
}
