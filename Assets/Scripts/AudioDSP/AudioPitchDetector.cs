using UnityEngine;

public static class AudioPitchDetector
{
    private const int BUFFER_SIZE = 4096;
    private const int BASS_MAX_FREQUENCY = 400;
    private const int BASS_MIN_FREQUENCY = 25;
    private const int DEFAULT_NOTE = MidiHelper.DEFAULT_NOTE;
    private static readonly float[] _monoBuffer = new float[BUFFER_SIZE]; // 0, 1, 2, 3
    private static readonly float[] _rawBuffer = new float[BUFFER_SIZE * 2]; // L0, R0, L1, R1...
    private static readonly float[] _correlationBuffer = new float[2048];

    public static int DetectPitch(AudioClip clip)
    {
        if (clip == null || clip.samples < BUFFER_SIZE) return DEFAULT_NOTE;
        int startOffset = (int)(clip.frequency * 0.05f);
        if (startOffset + BUFFER_SIZE > clip.samples) startOffset = 0;

        int channels = clip.channels;
        int totalSamplesToRead = BUFFER_SIZE * channels;
        clip.GetData(_rawBuffer, startOffset);

        if (channels == 1)
        {
            for (int i = 0; i < BUFFER_SIZE; i++)
            {
                _monoBuffer[i] = _rawBuffer[i];
            }
        }
        else if (channels == 2)
        {
            for (int i = 0; i < BUFFER_SIZE; i++)
            {   
                // среднее между двумя каналами кладем в моно буфер (среднее L0 и R0)
                _monoBuffer[i] = (_rawBuffer[i * 2] + _rawBuffer[i * 2 + 1]) * 0.5f; 
            }
        }

        int minLag = clip.frequency / BASS_MAX_FREQUENCY;
        int maxLag = clip.frequency / BASS_MIN_FREQUENCY;

        // Ограничиваем maxLag, чтобы не выйти за пределы массива
        if (maxLag >= _correlationBuffer.Length - 1)
            maxLag = _correlationBuffer.Length - 2;

        float maxCorrelation = -1f;

        // 1. Проход: считаем схожесть и находим максимум
        for (int lag = minLag; lag <= maxLag; lag++)
        {
            float sum = 0f;
            for (int i = 0; i < 1024; i++)
            {
                float diff = _monoBuffer[i] - _monoBuffer[i + lag];
                sum += diff * diff;
            }

            _correlationBuffer[lag] = sum;
            if (sum > maxCorrelation)
            {
                maxCorrelation = sum;
            }
        }

        int bestLag = -1;
        // Порог: берем 85% от абсолютного рекорда
        float threshold = maxCorrelation * 0.85f;

        // Ищем ПЕРВУЮ впадину (где разность меньше левого и правого соседа)
        for (int lag = minLag + 1; lag <= maxLag - 1; lag++)
        {
            // Если точка ниже левого и правого соседа (локальное дно)
            if (_correlationBuffer[lag] < _correlationBuffer[lag - 1] &&
                _correlationBuffer[lag] <= _correlationBuffer[lag + 1])
            {
                bestLag = lag;
                break; // НАШЛИ САМЫЙ ПЕРВЫЙ ЦИКЛ ВОЛНЫ И ВЫХОДИМ!
            }
        }

        float frequency = (float)clip.frequency / bestLag;

        int midiNote = Mathf.RoundToInt(69f + 12f * Mathf.Log(frequency / 440f, 2f));

        Debug.Log($"[PITCH DEBUG] Сэмпл: {clip.name} | Частота: {frequency:F1} Гц | Lag: {bestLag} | MIDI: {midiNote}");

        midiNote = Mathf.Clamp(midiNote, MidiHelper.MIN_NOTE_INDEX, MidiHelper.MAX_NOTE_INDEX);

        return midiNote;
    }
}
