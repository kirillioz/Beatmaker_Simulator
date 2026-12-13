using System;
using UnityEngine;

public class AudioSampleAnalyzer
{
    public const int WINDOW_SIZE = 16384;
    public const int HOP_SIZE = 8192;

    private float[] _interleavedBuffer = Array.Empty<float>();

    public int GetWindowCount(int totalSamples)
    {
        if (totalSamples < WINDOW_SIZE)
            return 0;

        int lastStart = totalSamples - WINDOW_SIZE;

        return 1 + (int)Math.Ceiling(
            lastStart / (double)HOP_SIZE
        );
    }

    public int GetWindowStartSample(
        int windowIndex,
        int totalSamples)
    {
        int windowCount = GetWindowCount(totalSamples);

        if (windowIndex < 0 || windowIndex >= windowCount)
            return -1;

        int regularStart = windowIndex * HOP_SIZE;
        int lastStart = totalSamples - WINDOW_SIZE;

        return Math.Min(regularStart, lastStart);
    }

    /// <summary>
    /// Читает одно окно AudioClip.
    /// Вызывать только из главного потока Unity.
    /// </summary>
    public bool TryReadMonoWindow(
        AudioClip clip,
        int startSample,
        float[] monoBuffer,
        out float rms)
    {
        rms = 0f;

        if (clip == null ||
            monoBuffer == null ||
            monoBuffer.Length < 4 ||
            clip.channels <= 0 ||
            clip.frequency <= 0)
        {
            return false;
        }

        if (startSample < 0 ||
            startSample + monoBuffer.Length > clip.samples)
        {
            return false;
        }

        int channels = clip.channels;

        int requiredSamples = monoBuffer.Length * channels;

        if (_interleavedBuffer.Length != requiredSamples)
        {
            _interleavedBuffer = new float[requiredSamples];
        }

        if (!clip.GetData(_interleavedBuffer, startSample))
            return false;

        // 1. Stereo / Multichannel -> Mono.

        double sampleSum = 0.0;

        for (int frame = 0; frame < monoBuffer.Length; frame++)
        {
            float channelSum = 0f;

            int frameStart = frame * channels;

            for (int channel = 0; channel < channels; channel++)
            {
                channelSum += _interleavedBuffer[
                    frameStart + channel
                ];
            }

            float monoSample = channelSum / channels;

            monoBuffer[frame] = monoSample;

            sampleSum += monoSample;
        }

        // 2. Удаление DC Offset.

        float mean = (float)(
            sampleSum / monoBuffer.Length
        );

        // 3. RMS.

        double squaredSum = 0.0;

        for (int i = 0; i < monoBuffer.Length; i++)
        {
            float sample = monoBuffer[i] - mean;

            monoBuffer[i] = sample;

            squaredSum += sample * sample;
        }

        rms = (float)Math.Sqrt(
            squaredSum / monoBuffer.Length
        );

        return true;
    }
}