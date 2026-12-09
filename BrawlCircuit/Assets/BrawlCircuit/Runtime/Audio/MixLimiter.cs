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
        [Tooltip("Seconds for the level to come back up after a peak.")]
        public float release = 0.15f;

        float gain = 1, sampleRate = 48000;
        public float GainReduction => gain; // 1 = untouched (shown in the Inspector while playing)

        void Awake() => sampleRate = AudioSettings.outputSampleRate;

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (!active) return;
            float th = Mathf.Clamp(threshold, 0.3f, 1f);
            float rel = 1 - Mathf.Exp(-1f / Mathf.Max(1, release * sampleRate));
            float att = 1 - Mathf.Exp(-1f / Mathf.Max(1, 0.0008f * sampleRate));
            for (int i = 0; i < data.Length; i += channels)
            {
                float peak = 0;
                for (int c = 0; c < channels; c++) peak = Mathf.Max(peak, Mathf.Abs(data[i + c]));
                float want = peak * gain > th ? th / Mathf.Max(peak, 1e-6f) : 1;
                gain += (want - gain) * (want < gain ? att : rel);
                for (int c = 0; c < channels; c++)
                {
                    float x = data[i + c] * gain;
                    // anything still over (the attack is never instant): rounded off instead of clipped
                    if (x > th) x = th + (1 - th) * (float)System.Math.Tanh((x - th) / (1 - th));
                    else if (x < -th) x = -th - (1 - th) * (float)System.Math.Tanh((-x - th) / (1 - th));
                    data[i + c] = x;
                }
            }
        }
    }
}
