// Standalone runner: loads the game data (StreamingAssets/data) and runs the sim
// checks (SimChecks + MoveChecks) without Unity. Exit code 0 = pass.
// (The JS<->C# parity traces were retired when Unity became the master copy.)
using System;
using System.IO;
using BrawlCircuit.Sim;
using BrawlCircuit.Tests;

class Program
{
    static int Main(string[] args)
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../BrawlCircuit/Assets"));
        bool matrix = Array.IndexOf(args, "--launch-matrix") >= 0; // print the launch test matrix instead of running the checks
        string only = null; // --only=<prefix>: just the checks whose name starts so (e.g. --only=crowd)
        int part = 0, parts = 1, at = -1; // --part=2/5: that fifth of the checks (run the five side by side)
        foreach (var a in args)
            if (!a.StartsWith("--")) root = Path.GetFullPath(a);
            else if (a.StartsWith("--only=")) only = a.Substring(7);
            else if (a.StartsWith("--part=")) { var q = a.Substring(7).Split('/'); part = int.Parse(q[0]) - 1; parts = int.Parse(q[1]); }
        GameData.LoadFromDirectory(Path.Combine(root, "StreamingAssets/data"));
        Console.WriteLine($"Loaded {GameData.Characters.Count} characters, {GameData.Stages.Count} stages");
        foreach (var a in args)
            if (a.StartsWith("--combat-report="))
            {
                string path = Path.GetFullPath(a.Substring(16));
                File.WriteAllText(path, CombatAudit.Report());
                Console.WriteLine("wrote " + path);
                return 0;
            }
        if (matrix)
        {
            Console.WriteLine(SimChecks.LaunchMatrix());
            return 0;
        }
        int fails = 0;
        foreach (var (name, check) in SimChecks.All())
        {
            if (only != null && !name.StartsWith(only)) continue;
            if (++at % parts != part) continue;
            string err;
            try { err = check(); } catch (Exception e) { err = e.ToString(); }
            Console.WriteLine((err == null ? "  ok   " : "  FAIL ") + name + (err == null ? "" : "\n       " + err));
            if (err != null) fails++;
        }
        Console.WriteLine(fails == 0 ? "\nALL PASSED" : $"\n{fails} FAILED");
        return fails == 0 ? 0 : 1;
    }
}
