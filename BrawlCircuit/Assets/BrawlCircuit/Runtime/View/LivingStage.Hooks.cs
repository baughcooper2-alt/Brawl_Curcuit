// What GameLoop and StageView call on a living stage: its sounds, its sound bed, and the opening hooks. No stage has
// an opening yet, so the opening hooks do nothing: a stage that gets one fills them in.
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class LivingStage
    {
        // Sound (GameLoop wires these): a one-shot by id (sounds/<id>.wav) at a volume, and a loaded clip for loops.
        public System.Action<string, float> play;
        public System.Func<string, AudioClip> clip;
        public float volume = 1;
        AudioSource ambience;
        float shakeRequest;

        // --- The opening (GameLoop runs its clock and holds the camera on the shots it asks for) ---------------------
        public float IntroLength => 0;
        public void BeginIntro() { }
        public void Intro(float t) { }
        public void SkipIntro() { }
        public bool IntroCamera(out Vector3 pose, out float weight)
        {
            pose = Vector3.zero;
            weight = 0;
            return false;
        }

        public float TakeShake()
        {
            float s = shakeRequest;
            shakeRequest = 0;
            return s;
        }

        // This tick's sim events the stage reacts to (none yet).
        public void OnEvents(SimWorld w) { }

        Color SandCol() => Color.Lerp(new Color(0.93f, 0.78f, 0.47f), new Color(0.78f, 0.58f, 0.3f), (float)rng.NextDouble());

        // The stage's own sound bed (living.ambience: a loop under the fight), its level following the wind.
        void Ambience()
        {
            string id = Json.Str(cfg, "ambience");
            if (string.IsNullOrEmpty(id) || clip == null) return;
            if (ambience == null)
            {
                var c = clip("stage/" + id);
                if (c == null) return;
                ambience = root.gameObject.AddComponent<AudioSource>();
                ambience.clip = c;
                ambience.loop = true;
                ambience.spatialBlend = 0;
                ambience.playOnAwake = false;
                ambience.Play();
            }
            ambience.volume = volume * (float)Json.Num(cfg, "ambienceVolume", 0.35) * (0.75f + 0.35f * wind / Mathf.Max(baseWind, 0.01f));
        }
    }
}
