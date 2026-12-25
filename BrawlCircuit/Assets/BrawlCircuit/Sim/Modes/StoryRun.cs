// =============================================================================
// StoryRun.cs - STORY: chapters told in short talks round a fight (StreamingAssets/data/story.json: every word, fighter and
// stage of it). Somebody has taken the Golden Bolt, and copies made of static are loose on the Circuit.
//
// A chapter: who you play, who's with you, who's against you (static: a copy in its own look; size; hp: a boss), the stage, and
// the lines before and after. A line is ["speaker", "words"]; "darwin:static" is a copy talking. What it looks like:
// Runtime/UI/GameUI.Story.cs.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public sealed class StoryLine
    {
        public string who, words;
        public bool copy;

        static StoryLine From(object o)
        {
            var l = (List<object>)o;
            var who = ((string)l[0]).Split(':');
            return new StoryLine { who = who[0], copy = who.Length > 1, words = (string)l[1] };
        }

        public static List<StoryLine> All(object chapter, string key) => (Json.Arr(chapter, key) ?? new List<object>()).ConvertAll(From);
    }

    public sealed class StoryChapter
    {
        public string id, name, stage, layout;
        public readonly List<RunSeat> seats = new List<RunSeat>(); // you first, who's with you, then the others
        public List<StoryLine> before, after;

        public string You => seats[0].charId;
        public bool Boss => seats.Exists(s => s.hp > 0);

        public static StoryChapter From(object o)
        {
            var c = new StoryChapter
            {
                id = Json.Str(o, "id"), name = Json.Str(o, "name"), stage = Json.Str(o, "stage"), layout = Json.Str(o, "layout", ""),
                before = StoryLine.All(o, "before"), after = StoryLine.All(o, "after"),
            };
            int mine = Json.Int(o, "stocks", 2), theirs = Json.Int(o, "foeStocks", 1);
            c.seats.Add(new RunSeat { charId = Json.Str(o, "you"), you = true, stocks = mine });
            if (Json.Obj(o, "mate") is Dictionary<string, object> mate) c.seats.Add(Seat(mate, 0, mine));
            foreach (var f in Json.Arr(o, "foes")) c.seats.Add(Seat(f, 1, theirs));
            return c;
        }

        static RunSeat Seat(object o, int team, int stocks) => new RunSeat
        {
            charId = Json.Str(o, "who"), team = team, level = Json.Int(o, "level", 3), stocks = stocks, copy = Json.Bool(o, "static"),
            size = Json.Num(o, "size", 1), hp = Json.Num(o, "hp"), poise = Json.Num(o, "poise"),
        };
    }

    public static class Story
    {
        public static string Name = "";
        public static readonly List<StoryChapter> Chapters = new List<StoryChapter>();

        public static void Load(object o)
        {
            Name = Json.Str(o, "name", "");
            Chapters.Clear();
            foreach (var c in Json.Arr(o, "chapters")) Chapters.Add(StoryChapter.From(c));
        }
    }

    public sealed class StoryRun : ModeRun
    {
        static readonly int[] LevelUp = { -1, 0, 2 }; // EASY, NORMAL, HARD
        static readonly double[] BossHp = { 0.75, 1, 1.25 };

        public readonly int at, difficulty;
        public readonly StoryChapter chapter;
        public readonly List<RunSeat> seats = new List<RunSeat>();
        public bool played, won;

        public StoryRun(int at, int difficulty)
        {
            this.at = at;
            this.difficulty = Math.Max(0, Math.Min(2, difficulty));
            chapter = Story.Chapters[at];
            foreach (var s in chapter.seats)
                seats.Add(new RunSeat
                {
                    charId = s.charId, you = s.you, team = s.team, stocks = s.stocks, copy = s.copy, size = s.size, skin = s.skin, poise = s.poise,
                    hp = s.hp * BossHp[this.difficulty], level = s.team == 0 ? s.level : Math.Max(1, Math.Min(9, s.level + LevelUp[this.difficulty])),
                });
        }

        public override bool Teams => seats.Count > 2;
        public override List<RunSeat> Line => seats;
        public override bool OwnEnd => true;

        public override void Setup(WorldConfig cfg)
        {
            played = won = raging = false;
            cfg.surge = cfg.supers = true;
            cfg.hazards = false;
            cfg.items = 0;
            for (int i = 0; i < cfg.players.Count && i < seats.Count; i++) seats[i].Into(cfg.players[i], Teams);
        }

        public override void OnTick(SimWorld w) => WatchBoss(w);

        public override void Ended(SimWorld w)
        {
            if (played) return;
            played = true;
            won = w.winnerTeam >= 0 ? w.winnerTeam == w.fighters[0].team : w.winner == 0;
        }

        public override void GiveUp() { if (!played) { played = true; won = false; } }
    }
}
