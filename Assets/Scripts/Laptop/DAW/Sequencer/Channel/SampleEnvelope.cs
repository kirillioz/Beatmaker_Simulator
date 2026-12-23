using System;
using UnityEngine;

public enum SampleEnvelopeTarget { Volume, Pan, Pitch }

[Serializable]
public class SampleEnvelope
{
    public bool enabled;
    [Range(0f, 2f)] public float attack = 0.01f;
    [Range(0f, 2f)] public float decay = 0.15f;
    [Range(0f, 1f)] public float sustain = 1f;
    [Range(0f, 3f)] public float release = 0.04f;

    public void CopyFrom(SampleEnvelope source)
    {
        if (source == null) return;
        enabled = source.enabled;
        attack = source.attack;
        decay = source.decay;
        sustain = source.sustain;
        release = source.release;
    }

    private float HeldLevel(float time)
    {
        if (attack > 0f && time < attack) return Mathf.Clamp01(time / attack);
        time -= attack;
        if (decay > 0f && time < decay) return Mathf.Lerp(1f, sustain, time / decay);
        return sustain;
    }

    // Release starts early enough to reach zero at the scheduled end.
    public float Evaluate(float elapsed, float duration)
    {
        elapsed = Mathf.Max(0f, elapsed);
        float releaseStart = Mathf.Max(0f, duration - release);
        if (elapsed < releaseStart || release <= 0f) return HeldLevel(elapsed);
        float releaseLength = Mathf.Max(0.0001f, duration - releaseStart);
        return HeldLevel(releaseStart) * (1f - Mathf.Clamp01((elapsed - releaseStart) / releaseLength));
    }
}
