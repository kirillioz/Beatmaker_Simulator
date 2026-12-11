using UnityEngine;

public static class AudioPitchDetector
{
    private const int BUFFER_SIZE = 4096;
    private const int COMPARISON_SIZE = 2048;

    private const int MIN_PITCH_FREQUENCY = 25;
    private const int MAX_PITCH_FREQUENCY = 1000;

    private const int DEFAULT_NOTE = MidiHelper.DEFAULT_NOTE;

    private const float MIN_SIGNAL_RMS = 0.00001f;

    // Порог YIN: чем меньше значение, тем надёжнее найденный период.
    private const float YIN_THRESHOLD = 0.15f;
    private const float MAX_ACCEPTED_CMND = 0.30f;

    private const int MAX_SUPPORTED_LAG =
        BUFFER_SIZE - COMPARISON_SIZE - 1;

    private static readonly float[] _monoBuffer =
        new float[BUFFER_SIZE];

    private static float[] _rawBuffer = new float[BUFFER_SIZE * 2];

    private static readonly float[] _differenceBuffer =
        new float[MAX_SUPPORTED_LAG + 1];

    /// <summary>
    /// Определяет MIDI-ноту.
    /// При отсутствии достоверного результата возвращает DEFAULT_NOTE.
    /// </summary>
    public static int DetectPitch(AudioClip clip)
    {
        return TryDetectPitch(clip, out int midiNote)
            ? midiNote
            : DEFAULT_NOTE;
    }

    /// <summary>
    /// Пытается определить MIDI-ноту.
    /// Возвращает false, если сигнал не подходит для надёжного определения.
    /// </summary>
    public static bool TryDetectPitch(
        AudioClip clip,
        out int midiNote)
    {
        midiNote = DEFAULT_NOTE;

        // 1. Проверяем аудиоклип.

        if (clip == null ||
            clip.samples < BUFFER_SIZE ||
            clip.channels <= 0 ||
            clip.frequency <= 0)
        {
            return false;
        }

        int channels = clip.channels;

        int startOffset = clip.frequency / 20;

        if (startOffset + BUFFER_SIZE > clip.samples)
            startOffset = 0;

        // 2. Подготавливаем буфер под количество каналов.

        int requiredSamples = BUFFER_SIZE * channels;

        if (_rawBuffer.Length != requiredSamples)
        {
            _rawBuffer = new float[requiredSamples];
        }

        // 3. Читаем аудиоданные.

        if (!clip.GetData(_rawBuffer, startOffset))
        {
            return false;
        }

        // 4. Преобразуем любой канал в Mono.

        double sampleSum = 0.0;

        for (int frame = 0; frame < BUFFER_SIZE; frame++)
        {
            float channelSum = 0f;

            int frameStart = frame * channels;

            for (int channel = 0; channel < channels; channel++)
            {
                channelSum +=
                    _rawBuffer[frameStart + channel];
            }

            float monoSample = channelSum / channels;

            _monoBuffer[frame] = monoSample;
            sampleSum += monoSample;
        }

        // 5. Удаляем постоянную составляющую (DC Offset)
        // и проверяем громкость сигнала.

        float mean = (float)(sampleSum / BUFFER_SIZE);

        double squaredSum = 0.0;

        for (int i = 0; i < BUFFER_SIZE; i++)
        {
            float sample = _monoBuffer[i] - mean;

            _monoBuffer[i] = sample;
            squaredSum += sample * sample;
        }

        float rms = Mathf.Sqrt(
            (float)(squaredSum / BUFFER_SIZE)
        );

        // Тишина или практически полное отсутствие сигнала.

        if (rms < MIN_SIGNAL_RMS)
            return false;

        // 6. Определяем допустимый диапазон периодов.

        int minLag = Mathf.Max(
            2,
            clip.frequency / MAX_PITCH_FREQUENCY
        );

        int maxLag = Mathf.Min(
            clip.frequency / MIN_PITCH_FREQUENCY,
            MAX_SUPPORTED_LAG
        );

        if (maxLag <= minLag + 1)
            return false;

        // 7. YIN Difference Function.
        // Считаем квадрат разности соседних участков сигнала.

        for (int lag = 1; lag <= maxLag; lag++)
        {
            double difference = 0.0;

            for (int i = 0; i < COMPARISON_SIZE; i++)
            {
                float delta =
                    _monoBuffer[i] -
                    _monoBuffer[i + lag];

                difference += delta * delta;
            }

            _differenceBuffer[lag] = (float)difference;
        }

        // 8. Cumulative Mean Normalized Difference.
        // Нормализуем разность, чтобы можно было использовать порог.

        double cumulativeDifference = 0.0;

        for (int lag = 1; lag <= maxLag; lag++)
        {
            float currentDifference =
                _differenceBuffer[lag];

            cumulativeDifference += currentDifference;

            if (cumulativeDifference <= 0.000000000001)
            {
                _differenceBuffer[lag] = 1f;
                continue;
            }

            _differenceBuffer[lag] =
                (float)(
                    currentDifference * lag /
                    cumulativeDifference
                );
        }

        // 9. Ищем первый достаточно выраженный минимум.

        int bestLag = -1;

        for (int lag = minLag; lag <= maxLag; lag++)
        {
            if (_differenceBuffer[lag] < YIN_THRESHOLD)
            {
                // Идём к самому низкому значению текущей впадины.

                while (
                    lag < maxLag &&
                    _differenceBuffer[lag + 1] <
                    _differenceBuffer[lag])
                {
                    lag++;
                }

                bestLag = lag;
                break;
            }
        }

        // Если порог не пройден, ищем лучший минимум.
        // При низкой достоверности отказываемся от определения.

        if (bestLag == -1)
        {
            float bestValue = float.MaxValue;

            for (int lag = minLag; lag <= maxLag; lag++)
            {
                if (_differenceBuffer[lag] < bestValue)
                {
                    bestValue = _differenceBuffer[lag];
                    bestLag = lag;
                }
            }

            if (bestValue > MAX_ACCEPTED_CMND)
                return false;
        }

        // 10. Уточняем положение минимума параболической интерполяцией.

        float refinedLag = bestLag;

        if (bestLag > minLag && bestLag < maxLag)
        {
            float previous = _differenceBuffer[bestLag - 1];
            float current = _differenceBuffer[bestLag];
            float next = _differenceBuffer[bestLag + 1];

            float denominator =
                previous - 2f * current + next;

            if (Mathf.Abs(denominator) > 0.000001f)
            {
                float offset =
                    0.5f * (previous - next) / denominator;

                refinedLag += Mathf.Clamp(offset, -0.5f, 0.5f);
            }
        }

        // 11. Переводим период в частоту.

        if (refinedLag <= 0f)
            return false;

        float frequency =
            clip.frequency / refinedLag;

        if (frequency <= 0f ||
            float.IsNaN(frequency) ||
            float.IsInfinity(frequency))
        {
            return false;
        }

        // 12. Переводим частоту в MIDI-номер.

        float midiValue =
            69f + 12f * Mathf.Log(frequency / 440f, 2f);

        if (float.IsNaN(midiValue) ||
            float.IsInfinity(midiValue))
        {
            return false;
        }

        midiNote = Mathf.Clamp(
            Mathf.RoundToInt(midiValue),
            MidiHelper.MIN_NOTE_INDEX,
            MidiHelper.MAX_NOTE_INDEX
        );

        return true;
    }
}