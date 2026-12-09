// =============================================================================
// Sim/Audio/VoicePolicy.cs - which of a fighter's own voice sounds to play, and how loud: the rules CombatAudio and the entrance
// follow, kept apart from Unity so the SimTests run them (Tests/Editor/AudioChecks.cs).
//
//  * Whose bank: voice/<key>_<what>_<n>.wav, the key the fighter's character, or for a duo's partner its own profile
//    (the M&M's: Red is "mms", Yellow "mmyellow"): the two never share a voice.
//  * A hit's cry by how hard it was: a heavy one (power >= HeavyPower, not launched) asks for <key>_damageHeavy, falling
//    back to the ordinary <key>_damage; a launch asks for _launch (else _damage), a KO for _ko.
//  * Duos: the leader's voice comes first. A partner's sound while its leader's is still sounding plays quieter
//    (PartnerDuck), and a leader's never gives way to a partner's.
// No UnityEngine here: pure logic over the sim's data.
// =============================================================================
using BrawlCircuit.Sim;

namespace BrawlCircuit.Audio
{
    public static class VoicePolicy
    {
        public const double HeavyPower = 0.55;     // a hit at least this strong (HitFx's 0..1 power) is a heavy one
        public const float PartnerDuck = 0.6f;     // a duo partner's voice under its leader's
        public const double DuckWindow = 0.35;     // ...within this many seconds of the leader's starting

        // The fighter's own voice bank key (voice/<key>_<what>_<n>).
        public static string Key(Fighter f)
        {
            if (f == null) return null;
            string ch = f.baseChar ?? f.charId;
            if (f.duoSecond)
            {
                try
                {
                    var duo = GameData.Character(ch).duo;
                    if (duo != null && !string.IsNullOrEmpty(duo.partnerProfile)) return duo.partnerProfile;
                }
                catch (System.Exception) { }
            }
            return ch;
        }

        // The categories to try for a hit's cry, best first (the caller takes the first one the bank has).
        public static string[] HurtCategories(bool launched, double power)
        {
            if (launched) return new[] { "launch", "damageHeavy", "damage" };
            if (power >= HeavyPower) return new[] { "damageHeavy", "damage" };
            return new[] { "damage" };
        }

        // The volume scale for a fighter's own voice sound now: a duo partner's, under its leader's.
        // partnerOfLeader: the fighter is a duo's partner; leaderStartedAgo: seconds since the leader's last voice sound
        // started (negative or NaN: none).
        public static float DuoScale(bool partnerOfLeader, double leaderStartedAgo)
        {
            if (!partnerOfLeader || double.IsNaN(leaderStartedAgo) || leaderStartedAgo < 0) return 1f;
            return leaderStartedAgo <= DuckWindow ? PartnerDuck : 1f;
        }
    }
}
