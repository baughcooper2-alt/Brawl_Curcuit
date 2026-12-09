// =============================================================================
// SeededRng.cs - mulberry32, identical output to src/core/rng.js.
// The state lives in world / CPU state so replays & rollback reproduce it.
// =============================================================================
namespace BrawlCircuit.Sim
{
    public class SeededRng
    {
        public uint state;

        public SeededRng(uint seed) { state = seed; }

        public SeededRng Clone() => new SeededRng(state);

        // Float in [0, 1).
        public double Next()
        {
            unchecked
            {
                uint t = state = state + 0x6D2B79F5u;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        // Integer in [min, max] inclusive.
        public int Int(int min, int max) => min + (int)System.Math.Floor(Next() * (max - min + 1));

        public bool Chance(double p) => Next() < p;
    }
}
