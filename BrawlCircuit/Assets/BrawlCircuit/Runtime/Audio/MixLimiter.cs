// =============================================================================
// MixLimiter.cs - a peak limiter on the AudioListener (the final mix), so a
// four-player brawl stacking smash impacts never clips or crackles: the level
// is pulled down smoothly whenever the mix would go over the threshold (fast
// attack, gentle release), with a soft clip catching anything left over.
// Runs on the audio thread; touches nothing but the samples. GameLoop adds it
// next to the listener; CombatFeel's audio tuning switches it and sets the
// threshold.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit.Audio
{
    public class MixLimiter : MonoBehaviour
    {
        [Tooltip("Limit the final mix (CombatAudioSettings: Mix limiter).")]
        public bool active = true;
        [Range(0.5f, 1)] public float threshold = 0.85f;
        [Tooltip("How loud the whole mix is (applied first, always): set so a busy four-player match measures about -20 LUFS.")]
        [Range(0.1f, 1)] public float level = 0.38f;
        [Tooltip("The loudest a sample may ever be (0.89: -1 dB).")]
        [Range(0.6f, 1)] public float ceiling = 0.89f;
        [Tooltip("Seconds for the level to come back up after a peak.")]
        public float release = 0.15f;

        float gain = 1, sampleRate = 48000;
        public float GainReduction => gain; // 1 = untouched (shown in the Inspector while playing)

        void Awake() => sampleRate = AudioSettings.outputSampleRate;

        void OnAudioFilterRead(float[] data, int channels)
        {
            float lv = level;
            if (!active) { for (int i = 0; i < data.Length; i++) data[i] *= lv; return; }
            float top = Mathf.Clamp(ceiling, 0.4f, 1f), th = Mathf.Clamp(threshold, 0.3f, top - 0.01f);
            float rel = 1 - Mathf.Exp(-1f / Mathf.Max(1, release * sampleRate));
            float att = 1 - Mathf.Exp(-1f / Mathf.Max(1, 0.0008f * sampleRate));
            for (int i = 0; i < data.Length; i += channels)
            {
                float peak = 0;
                for (int c = 0; c < channels; c++) peak = Mathf.Max(peak, Mathf.Abs(data[i + c] * lv));
                float want = peak * gain > th ? th / Mathf.Max(peak, 1e-6f) : 1;
                gain += (want - gain) * (want < gain ? att : rel);
                for (int c = 0; c < channels; c++)
                {
                    float x = data[i + c] * lv * gain;
                    // anything still over (the attack is never instant): rounded off instead of clipped
                    if (x > th) x = th + (top - th) * (float)System.Math.Tanh((x - th) / (top - th));
                    else if (x < -th) x = -th - (top - th) * (float)System.Math.Tanh((-x - th) / (top - th));
                    data[i + c] = x;
                }
            }
        }
    }
}
