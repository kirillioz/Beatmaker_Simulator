using UnityEngine;

public class AudioPitchDetectorTest : MonoBehaviour
{
    [ContextMenu("Run Synthetic Pitch Tests")]
    private void RunTests()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Запусти Play Mode перед тестированием.");
            return;
        }

        TestNote("C2", 65.406f, 36);
        TestNote("G3", 196.0f, 55);
        TestNote("A4", 440.0f, 69);
        TestNote("E1", 41.203f, 28);

        TestHarmonicSignal();
    }

    private void TestNote(
        string noteName,
        float frequency,
        int expectedMidi)
    {
        const int sampleRate = 44100;
        const int sampleCount = 44100;

        AudioClip clip = AudioClip.Create(
            "Test_" + noteName,
            sampleCount,
            1,
            sampleRate,
            false
        );

        float[] samples = new float[sampleCount];

        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = 0.5f * Mathf.Sin(
                2f * Mathf.PI * frequency * i / sampleRate
            );
        }

        clip.SetData(samples, 0);

        bool success = AudioPitchDetector.TryDetectPitch(
            clip,
            out int detectedMidi
        );

        Debug.Log(
            $"[Pitch Test] {noteName} | " +
            $"Frequency: {frequency} Hz | " +
            $"Expected MIDI: {expectedMidi} | " +
            $"Detected MIDI: {detectedMidi} | " +
            $"Result: {(success && detectedMidi == expectedMidi ? "PASS" : "FAIL")}"
        );

        Destroy(clip);
    }

    private void TestHarmonicSignal()
    {
        const int sampleRate = 44100;
        const int sampleCount = 44100;

        const float fundamental = 65.406f;

        AudioClip clip = AudioClip.Create(
            "C2_Strong_Third_Harmonic",
            sampleCount,
            1,
            sampleRate,
            false
        );

        float[] samples = new float[sampleCount];

        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;

            samples[i] =
                0.15f * Mathf.Sin(2f * Mathf.PI * fundamental * time) +
                0.30f * Mathf.Sin(2f * Mathf.PI * fundamental * 2f * time) +
                0.80f * Mathf.Sin(2f * Mathf.PI * fundamental * 3f * time);
        }

        clip.SetData(samples, 0);

        bool success = AudioPitchDetector.TryDetectPitch(
            clip,
            out int detectedMidi
        );

        Debug.Log(
            $"[Harmonic Test] Expected: C2 (36) | " +
            $"Detected: {detectedMidi} | " +
            $"Success: {success}"
        );

        Destroy(clip);
    }
}