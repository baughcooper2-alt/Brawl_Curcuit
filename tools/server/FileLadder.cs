// The ladder, kept in a text file: a line a player, written again (to a new file, then swapped in) a few seconds after a change.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BrawlCircuit.Sim;

sealed class FileLadder : ILadder
{
    readonly string path;
    readonly object door = new object();
    readonly Dictionary<string, LadderEntry> all = new Dictionary<string, LadderEntry>();
    bool dirty;

    public int Players { get { lock (door) return all.Count; } }

    public FileLadder(string path)
    {
        this.path = path;
        if (!File.Exists(path)) return;
        int at = 0;
        foreach (var line in File.ReadAllLines(path))
        {
            at++;
            var p = line.Split('\t');
            if (p.Length < 19) { if (line.Length > 0) Console.WriteLine("ladder line " + at + " can't be read: left out"); continue; }
            try
            {
                int N(int i) => int.Parse(p[i], CultureInfo.InvariantCulture);
                var e = new LadderEntry { id = p[0], name = Net.Name(p[1]), season = N(2) };
                for (int m = 0; m < 4; m++) { e.rating[m] = N(3 + m * 4); e.wins[m] = N(4 + m * 4); e.losses[m] = N(5 + m * 4); e.last[m] = N(6 + m * 4); }
                all[e.id] = e;
            }
            catch (FormatException) { Console.WriteLine("ladder line " + at + " can't be read: left out"); }
        }
    }

    public LadderEntry Get(string id)
    {
        lock (door) return all.TryGetValue(id, out var e) ? e : new LadderEntry { id = id, name = "PLAYER", season = Net.Season(DateTime.UtcNow) };
    }

    // (only someone who has played a ranked match is kept)
    public void Put(LadderEntry e)
    {
        bool played = false;
        for (int m = 0; m < 4; m++) played |= e.wins[m] + e.losses[m] > 0 || e.last[m] >= 0;
        if (!played) return;
        lock (door) { all[e.id] = e; dirty = true; }
    }

    public List<LadderEntry> Top(int mode, int season, int n)
    {
        lock (door)
        {
            var l = new List<LadderEntry>();
            foreach (var e in all.Values) if (e.season == season && e.wins[mode] + e.losses[mode] > 0) l.Add(e);
            l.Sort((a, b) => b.rating[mode].CompareTo(a.rating[mode]));
            return l.Count > n ? l.GetRange(0, n) : l;
        }
    }

    public void Save()
    {
        var sb = new StringBuilder();
        lock (door)
        {
            if (!dirty) return;
            dirty = false;
            foreach (var e in all.Values)
            {
                sb.Append(e.id).Append('\t').Append(e.name).Append('\t').Append(e.season);
                for (int m = 0; m < 4; m++) sb.Append('\t').Append(e.rating[m]).Append('\t').Append(e.wins[m]).Append('\t').Append(e.losses[m]).Append('\t').Append(e.last[m]);
                sb.Append('\n');
            }
        }
        try
        {
            File.WriteAllText(path + ".new", sb.ToString());
            File.Move(path + ".new", path, true);
        }
        catch (IOException e) { lock (door) dirty = true; Console.WriteLine("the ladder couldn't be written: " + e.Message); }
    }
}
