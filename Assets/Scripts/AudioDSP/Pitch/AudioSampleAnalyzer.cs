using System;
using UnityEngine;

/// <summary>
/// Читает PCM-данные AudioClip и подготавливает их для Pitch Detection.
/// AudioClip.GetData вызывается на главном потоке.
/// Преобразование в mono, удаление DC Offset и RMS выполняются отдельно
/// и могут безопасно запускаться в фоновом потоке.
/// </summary>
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
    /// Копирует одно interleaved-окно из AudioClip.
    /// Вызывать только из главного потока Unity.
    /// Возвращённый буфер принадлежит этому анализатору и переиспользуется.
    /// </summary>
    public bool TryReadInterleavedWindow(
        AudioClip clip,
        int startSample,
        out float[] interleavedBuffer,
        out int channelCount)
    {
        interleavedBuffer = null;
        channelCount = 0;

        if (clip == null ||
            clip.channels <= 0 ||
            clip.frequency <= 0 ||
            startSample < 0 ||
            startSample > clip.samples - WINDOW_SIZE)
        {
            return false;
        }

        int channels = clip.channels;
        int requiredSamples = WINDOW_SIZE * channels;

        if (_interleavedBuffer.Length != requiredSamples)
            _interleavedBuffer = new float[requiredSamples];

        if (!clip.GetData(_interleavedBuffer, startSample))
            return false;

        interleavedBuffer = _interleavedBuffer;
        channelCount = channels;
        return true;
    }

    /// <summary>
    /// Downmix в mono, удаление DC Offset и расчёт RMS.
    /// Метод не обращается к Unity API и может выполняться в фоне.
    /// </summary>
    public float ConvertToMonoAndMeasure(
        float[] interleavedBuffer,
        int channelCount,
        float[] monoBuffer)
    {
        if (interleavedBuffer == null ||
            monoBuffer == null ||
            monoBuffer.Length == 0 ||
            channelCount <= 0 ||
            interleavedBuffer.Length != monoBuffer.Length * channelCount)
        {
            return 0f;
        }

        double sampleSum = 0.0;

        // 1. Stereo / Multichannel -> Mono.
        for (int frame = 0; frame < monoBuffer.Length; frame++)
        {
            float channelSum = 0f;
            int frameStart = frame * channelCount;

            for (int channel = 0; channel < channelCount; channel++)
            {
                channelSum += interleavedBuffer[
                    frameStart + channel
                ];
            }

            float monoSample = channelSum / channelCount;
            monoBuffer[frame] = monoSample;
            sampleSum += monoSample;
        }

        // 2. Удаление DC Offset.
        float mean = (float)(sampleSum / monoBuffer.Length);

        // 3. RMS.
        double squaredSum = 0.0;

        for (int i = 0; i < monoBuffer.Length; i++)
        {
            float sample = monoBuffer[i] - mean;
            monoBuffer[i] = sample;
            squaredSum += sample * sample;
        }

        return (float)Math.Sqrt(
            squaredSum / monoBuffer.Length
        );
    }

    /// <summary>
    /// Совместимый вспомогательный метод для возможных старых вызовов.
    /// Вызывать только из главного потока Unity.
    /// </summary>
    public bool TryReadMonoWindow(
        AudioClip clip,
        int startSample,
        float[] monoBuffer,
        out float rms)
    {
        rms = 0f;

        if (monoBuffer == null || monoBuffer.Length != WINDOW_SIZE)
            return false;

        if (!TryReadInterleavedWindow(
                clip,
                startSample,
                out float[] interleavedBuffer,
                out int channelCount))
        {
            return false;
        }

        rms = ConvertToMonoAndMeasure(
            interleavedBuffer,
            channelCount,
            monoBuffer
        );

        return true;
    }
}
