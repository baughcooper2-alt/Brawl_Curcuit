// =============================================================================
// InputFrame.cs - the ONLY thing the simulation receives each tick: two
// quantized sticks and a button mask (port of src/input/inputFrame.js).
// =============================================================================
namespace BrawlCircuit.Sim
{
    public static class Btn
    {
        public const int Attack = 1, Special = 2, Jump = 4, Shield = 8, Grab = 16, Taunt = 32;
        // The d-pad's taunts (Taunt is up): pressed, a fighter on the ground does that taunt if he has one.
        public const int TauntSide = 64, TauntDown = 128;
        // Both bumpers (both grab buttons) held together: the Surge Meter's button (Engine/Meter.cs): amplify a special, the
        // 2-bar break while being hit, the Circuit Breaker when it's full.
        public const int Amp = 256;
        // The d-pad's left (TauntSide is then its right): a fighter's left taunt (Darwin's book), else their side taunt.
        public const int TauntLeft = 512;
        // The right trigger and A together: the best super the Surge Meter has filled (Engine/Meter.cs). Unlike Amp it never
        // breaks a combo or amplifies a special, so mashing out of a hit can't spend the bars.
        public const int Super = 1024;
        // While a ghost of the fighter is out (Kurenai's, Engine/Kurenai.cs): its quick attack and its strong one. A pad sends them
        // for X and Y, which don't jump meanwhile (Runtime/Input/Controllers.cs).
        public const int GhostQuick = 2048, GhostStrong = 4096;
        public static readonly int[] List = { Attack, Special, Jump, Shield, Grab, Taunt, Amp, Super, GhostQuick, GhostStrong };
    }

    public struct InputFrame
    {
        public double lx, ly, cx, cy;
        public int buttons;

        public static double Quantize(double v)
        {
            if (v > 1) v = 1;
            if (v < -1) v = -1;
            return SimMath.JsRound(v * 100) / 100;
        }

        public static InputFrame Make(double lx = 0, double ly = 0, double cx = 0, double cy = 0, int buttons = 0)
        {
            return new InputFrame { lx = Quantize(lx), ly = Quantize(ly), cx = Quantize(cx), cy = Quantize(cy), buttons = buttons };
        }

        public static readonly InputFrame Neutral = new InputFrame();

        public bool Equals(InputFrame o) => lx == o.lx && ly == o.ly && cx == o.cx && cy == o.cy && buttons == o.buttons;
        public override string ToString() => $"({lx},{ly} c{cx},{cy} b{buttons})";
    }
}
