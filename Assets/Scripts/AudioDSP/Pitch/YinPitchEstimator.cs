using UnityEngine;

public class YinPitchEstimator
{
    // Размер окна сравнения.
    private const int COMPARISON_SIZE = 8192;

    // Диапазон частот.
    private const int MIN_PITCH_FREQUENCY = 25;
    private const int MAX_PITCH_FREQUENCY = 1000;

    // Старый порог сохраняем.
    // Теперь он будет использоваться при оценке кандидатов.
    public const float YIN_THRESHOLD = 0.16f;

    // Буфер разностей.
    private float[] _differenceBuffer = new float[8192];


    /// <summary>
    /// Анализирует один Mono-участок аудио
    /// и возвращает несколько лучших кандидатов.
    ///
    /// Результаты сортируются по CMND:
    /// чем меньше значение, тем лучше периодичность.
    /// </summary>
    public int AnalyzeWindow(
        float[] monoSamples,
        int sampleRate,
        int windowStartSample,
        PitchCandidate[] candidates)
    {
        if (monoSamples == null ||
            candidates == null ||
            candidates.Length == 0 ||
            sampleRate <= 0 ||
            monoSamples.Length < 4)
        {
            return 0;
        }

        // 1. Определяем размер окна сравнения.

        int comparisonSize = Mathf.Min(
            COMPARISON_SIZE,
            monoSamples.Length / 2
        );

        // 2. Определяем допустимые периоды.

        int minLag = Mathf.Max(
            2,
            Mathf.CeilToInt(
                sampleRate / (float)MAX_PITCH_FREQUENCY
            )
        );

        int maxLag = Mathf.Min(
            Mathf.FloorToInt(
                sampleRate / (float)MIN_PITCH_FREQUENCY
            ),
            monoSamples.Length - comparisonSize - 1
        );

        if (maxLag <= minLag + 1)
            return 0;

        // При необходимости увеличиваем рабочий буфер.

        if (_differenceBuffer.Length <= maxLag)
        {
            _differenceBuffer = new float[maxLag + 1];
        }


        // 3. YIN Difference Function.

        for (int lag = 1; lag <= maxLag; lag++)
        {
            double difference = 0.0;

            for (int i = 0; i < comparisonSize; i++)
            {
                float delta =
                    monoSamples[i] -
                    monoSamples[i + lag];

                difference += delta * delta;
            }

            _differenceBuffer[lag] = (float)difference;
        }


        // 4. Cumulative Mean Normalized Difference.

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


        // 5. Собираем лучшие локальные минимумы.

        int candidateCount = 0;

        for (int lag = minLag + 1; lag < maxLag; lag++)
        {
            float previous = _differenceBuffer[lag - 1];
            float current = _differenceBuffer[lag];
            float next = _differenceBuffer[lag + 1];

            // Проверяем локальный минимум.

            if (current > previous || current >= next)
                continue;

            if (current < 0f ||
                float.IsNaN(current) ||
                float.IsInfinity(current))
            {
                continue;
            }

            // Уточняем положение минимума.

            float refinedLag = RefineLag(lag, minLag, maxLag);

            if (refinedLag <= 0f)
                continue;

            float frequency =
                sampleRate / refinedLag;

            if (frequency <= 0f ||
                float.IsNaN(frequency) ||
                float.IsInfinity(frequency))
            {
                continue;
            }

            // Создаём кандидата.

            PitchCandidate candidate = new PitchCandidate(
                frequency,
                refinedLag,
                current,
                windowStartSample
            );

            // Вставляем его в список лучших результатов.

            InsertCandidate(
                candidates,
                ref candidateCount,
                candidate
            );
        }

        return candidateCount;
    }


    /// <summary>
    /// Уточняет период параболической интерполяцией.
    /// </summary>
    private float RefineLag(
        int lag,
        int minLag,
        int maxLag)
    {
        if (lag <= minLag || lag >= maxLag)
            return lag;

        float previous = _differenceBuffer[lag - 1];
        float current = _differenceBuffer[lag];
        float next = _differenceBuffer[lag + 1];

        float denominator =
            previous - 2f * current + next;

        if (Mathf.Abs(denominator) < 0.000001f)
            return lag;

        float offset =
            0.5f * (previous - next) / denominator;

        return lag + Mathf.Clamp(offset, -0.5f, 0.5f);
    }


    /// <summary>
    /// Вставляет кандидата в отсортированный массив.
    /// Меньший CMND имеет более высокий приоритет.
    /// </summary>
    private void InsertCandidate(
        PitchCandidate[] candidates,
        ref int candidateCount,
        PitchCandidate candidate)
    {
        int insertIndex = 0;

        while (
            insertIndex < candidateCount &&
            candidates[insertIndex].Cmnd <= candidate.Cmnd)
        {
            insertIndex++;
        }

        // Кандидат хуже всех уже сохранённых.
        if (insertIndex >= candidates.Length)
            return;

        int lastIndex = Mathf.Min(
            candidateCount,
            candidates.Length - 1
        );

        // Освобождаем место под нового кандидата.

        for (int i = lastIndex; i > insertIndex; i--)
        {
            candidates[i] = candidates[i - 1];
        }

        candidates[insertIndex] = candidate;

        if (candidateCount < candidates.Length)
        {
            candidateCount++;
        }
    }
}