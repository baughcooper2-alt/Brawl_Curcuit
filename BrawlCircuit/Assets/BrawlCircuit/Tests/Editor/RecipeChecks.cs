// =============================================================================
// RecipeChecks.cs - the Move Lab's QUICK START (Sim/Data/MoveRecipes.cs): every recipe with every mix of choices makes a
// move the studio and the game can use: keys inside the animation, the hit inside it after the wind-up, the hitting part
// mirrored on the left side, damage and launch in range, and a round trip through the saved JSON unchanged.
// =============================================================================
using System;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class RecipeChecks
    {
        public static string EveryMixWorks()
        {
            foreach (var r in MoveRecipes.All)
                for (int side = 0; side < 2; side++)
                    for (int speed = 0; speed < 3; speed++)
                        for (int power = 0; power < 3; power++)
                            for (int reach = 0; reach < 3; reach++)
                                for (int windup = 0; windup < 3; windup++)
                                    for (int launch = 0; launch < MoveRecipes.Launches.Length; launch++)
                                    {
                                        var c = new RecipeChoices { side = side, speed = speed, power = power, reach = reach, windup = windup, launch = launch };
                                        var a = MoveRecipes.Make(r, c, "t", "idle");
                                        string at = $"{r.id} side {side} speed {speed} power {power} reach {reach} windup {windup} launch {launch}";
                                        if (a.hits.Count != 1) return at + ": " + a.hits.Count + " hit points";
                                        var h = a.hits[0];
                                        if (h.f < 2 || h.f + h.len > a.frames - 1) return at + $": hit on {h.f} for {h.len} in {a.frames} frames";
                                        if (side == 1 && r.part.EndsWith(".r") && !h.part.EndsWith(".l")) return at + ": left side hits with " + h.part;
                                        foreach (var kv in a.keys)
                                        {
                                            if (Array.IndexOf(CustomAnim.Parts, kv.Key) < 0) return at + ": unknown part " + kv.Key;
                                            foreach (var k in kv.Value)
                                            {
                                                if (k.f <= 0 || k.f >= a.frames - 1) return at + $": {kv.Key} key on frame {k.f} of {a.frames}";
                                                if (Math.Abs(k.ahead) > 1 || Math.Abs(k.up) > 1) return at + $": {kv.Key} key far off ({k.ahead}, {k.up})";
                                            }
                                        }
                                        if (a.dmg < 2 || a.dmg > 25) return at + ": damage " + a.dmg;
                                        if (a.power <= 0 || a.angle < 0 || a.angle > 361) return at + $": launch {a.angle} x{a.power}";
                                        var back = CustomAnim.From("t", Json.Parse(JsonText.Write(a.ToJson(), "", null)));
                                        if (back == null || JsonText.Write(back.ToJson(), "", null) != JsonText.Write(a.ToJson(), "", null)) return at + ": changes through JSON";
                                    }
            return null;
        }
    }
}
