using UnityEngine;

public class AudioSampleAnalyzer
{
    // Размер одного окна: примерно 372 мс при 44,1 кГц.
    public const int WINDOW_SIZE = 16384;

    // Смещение между окнами: 50% перекрытия.
    public const int HOP_SIZE = 8192;

    // Буфер исходных аудиоданных с учётом каналов.
    private float[] _interleavedBuffer = new float[0];


    /// <summary>
    /// Возвращает количество окон для анализа AudioClip.
    /// Последнее окно выравнивается по концу сэмпла.
    /// </summary>
    public int GetWindowCount(
        int totalSamples,
        int windowSize,
        int hopSize)
    {
        if (windowSize <= 0 ||
            hopSize <= 0 ||
            totalSamples < windowSize)
        {
            return 0;
        }

        int lastStart = totalSamples - windowSize;

        return 1 + Mathf.CeilToInt(
            lastStart / (float)hopSize
        );
    }


    /// <summary>
    /// Возвращает начальную позицию окна в аудиосэмплах.
    /// </summary>
    public int GetWindowStartSample(
        int windowIndex,
        int totalSamples,
        int windowSize,
        int hopSize)
    {
        int windowCount = GetWindowCount(
            totalSamples,
            windowSize,
            hopSize
        );

        if (windowIndex < 0 || windowIndex >= windowCount)
            return -1;

        int regularStart = windowIndex * hopSize;
        int lastStart = totalSamples - windowSize;

        // Последнее окно обязательно должно помещаться в клип.
        return Mathf.Min(regularStart, lastStart);
    }


    /// <summary>
    /// Читает заданное окно AudioClip и преобразует его в Mono.
    /// Удаляет DC Offset и рассчитывает RMS.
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

        // Проверяем границы окна.
        if (startSample < 0 ||
            startSample + monoBuffer.Length > clip.samples)
        {
            return false;
        }

        int channels = clip.channels;

        // Рассчитываем размер исходного буфера.
        int requiredSamples = monoBuffer.Length * channels;

        // Переиспользуем буфер, чтобы не создавать массив
        // заново при каждом окне анализа.
        if (_interleavedBuffer.Length != requiredSamples)
        {
            _interleavedBuffer = new float[requiredSamples];
        }

        // Читаем аудиоданные из клипа.
        if (!clip.GetData(_interleavedBuffer, startSample))
        {
            return false;
        }


        // 1. Преобразуем многоканальный сигнал в Mono.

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


        // 2. Удаляем постоянную составляющую (DC Offset).

        float mean = (float)(
            sampleSum / monoBuffer.Length
        );

        double squaredSum = 0.0;

        for (int i = 0; i < monoBuffer.Length; i++)
        {
            float sample = monoBuffer[i] - mean;

            monoBuffer[i] = sample;
            squaredSum += sample * sample;
        }


        // 3. Рассчитываем RMS.

        rms = Mathf.Sqrt(
            (float)(squaredSum / monoBuffer.Length)
        );

        return true;
    }
}