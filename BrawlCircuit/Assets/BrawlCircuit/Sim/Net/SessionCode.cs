// =============================================================================
// SessionCode.cs - an online game's code (ONLINE > CREATE GAME): a fighter's name and two digits, at most 7
// characters, e.g. "PETER34", "PERRY29". A name longer than five letters is shortened: data/online.json's
// "codeNames" (cartman: CARTM, masterchief: CHIEF...), else the fighter id's first five letters. The player
// joining types it in (JOIN GAME); Normalize forgives case, spaces and dashes.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace BrawlCircuit.Sim
{
    public static class SessionCode
    {
        public const int MaxName = 5, MaxLength = MaxName + 2;

        // The name part for a fighter: its codeNames entry, else its id, letters only, upper case, cut to five.
        public static string NameFor(string fighterId, IDictionary<string, string> codeNames)
        {
            string src = codeNames != null && fighterId != null && codeNames.TryGetValue(fighterId, out var n) ? n : fighterId;
            var sb = new StringBuilder();
            foreach (char c in src ?? "")
                if (c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z') sb.Append(char.ToUpperInvariant(c));
            if (sb.Length > MaxName) sb.Length = MaxName;
            return sb.Length > 0 ? sb.ToString() : "BRAWL";
        }

        // A fresh code: a random fighter's name and two random digits.
        public static string Make(IList<string> fighterIds, IDictionary<string, string> codeNames, Random rng)
        {
            string id = fighterIds != null && fighterIds.Count > 0 ? fighterIds[rng.Next(fighterIds.Count)] : null;
            return NameFor(id, codeNames) + rng.Next(100).ToString("00");
        }

        // What was typed, as a code: upper case, only letters and digits kept. (Not checked: IsValid does that.)
        public static string Normalize(string typed)
        {
            var sb = new StringBuilder();
            foreach (char c in typed ?? "")
            {
                char u = char.ToUpperInvariant(c);
                if (u >= 'A' && u <= 'Z' || u >= '0' && u <= '9') sb.Append(u);
            }
            return sb.ToString();
        }

        // One to five letters then exactly two digits.
        public static bool IsValid(string code)
        {
            if (code == null || code.Length < 3 || code.Length > MaxLength) return false;
            int letters = code.Length - 2;
            for (int i = 0; i < code.Length; i++)
            {
                char c = code[i];
                bool ok = i < letters ? c >= 'A' && c <= 'Z' : c >= '0' && c <= '9';
                if (!ok) return false;
            }
            return true;
        }
    }
}
