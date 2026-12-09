using UnityEngine;

namespace BrawlCircuit.View
{
    // A flipbook cameo walking back and forth instead of standing (stage JSON cameo "walk": {"from", "to" (x, the stage's
    // units), "speed" (units a second), "pause" (seconds stood at each end), "phase" (seconds into its walk)}): it waddles
    // along at a steady pace on its sheet's first pose, rocking side to side and bobbing a little with each step (the
    // steps keyed to the ground it covers), turns to face the way it goes, and stands still a moment at each end. The
    // Plaza's penguins. Sheets declaring walkCycle use actual distance-based frames. Presentation only, on view time.
    public sealed class CameoWalker : MonoBehaviour
    {
        StageCameoFlipbook book; float from, to, speed = 30, pause = 1.5f, phase, height = 50; Vector3 home;
        public void Init(StageCameoFlipbook b, float from, float to, float speed, float pause, float phase, float height)
        {
            book = b; this.from = from; this.to = to; this.speed = Mathf.Max(1, speed); this.pause = Mathf.Max(0, pause); this.phase = phase;
            this.height = height; home = transform.localPosition; if (book != null) book.autoPlay = false; Step(0);
        }
        void Update() => Step(Time.time);
        void Step(float t)
        {
            float leg = Mathf.Abs(to - from) / speed, cycle = 2 * (leg + pause), c = Mathf.Repeat(t + phase, Mathf.Max(0.01f, cycle));
            float x, walked; int dir; bool moving;
            if (c < leg) { walked = c * speed; x = from + Mathf.Sign(to - from) * walked; dir = (int)Mathf.Sign(to - from); moving = true; }
            else if (c < leg + pause) { walked = 0; x = to; dir = (int)Mathf.Sign(to - from); moving = false; }
            else if (c < 2 * leg + pause) { walked = (c - leg - pause) * speed; x = to - Mathf.Sign(to - from) * walked; dir = -(int)Mathf.Sign(to - from); moving = true; }
            else { walked = 0; x = from; dir = -(int)Mathf.Sign(to - from); moving = false; }
            bool realWalk = book != null && book.HasWalkCycle;
            float stride = height * 0.22f, k = walked / Mathf.Max(0.01f, stride) * Mathf.PI;   // (a step every stride covered)
            transform.localPosition = new Vector3(x, home.y + (moving && !realWalk ? Mathf.Abs(Mathf.Sin(k)) * height * 0.035f : 0), home.z);
            transform.localRotation = Quaternion.Euler(0, 0, moving && !realWalk ? Mathf.Sin(k) * 7 : 0);
            transform.localScale = new Vector3(dir < 0 ? -1 : 1, 1, 1);
            if (book != null) book.SetFrame(realWalk ? (moving ? book.FrameAtDistance(walked) : book.IdleFrame) : 0);
        }
    }
}
