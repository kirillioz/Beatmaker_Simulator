using UnityEngine;

public class PitchCandidateAggregator
{
    private const float FREQUENCY_TOLERANCE_CENTS = 45f;
    private const float MIN_WINDOW_SUPPORT_RATIO = 0.5f;

    private int[] _windowStarts = new int[0];
    private float[] _windowFrequencies = new float[0];
    private float[] _windowCmnd = new float[0];
    private bool[] _windowPassedThreshold = new bool[0];

    public bool TryAggregate(
        PitchCandidate[] candidates,
        int candidateCount,
        int totalWindowCount,
        out float selectedFrequency,
        out float averageCmnd,
        out int supportingWindows,
        out float supportRatio)
    {
        selectedFrequency = 0f;
        averageCmnd = 1f;
        supportingWindows = 0;
        supportRatio = 0f;

        if (candidates == null ||
            candidateCount <= 0 ||
            totalWindowCount <= 0)
        {
            return false;
        }

        candidateCount = Mathf.Min(
            candidateCount,
            candidates.Length
        );

        EnsureCapacity(candidateCount);

        // 1. Выбираем одного представителя от каждого окна.

        int windowCount = 0;

        for (int i = 0; i < candidateCount; i++)
        {
            PitchCandidate current = candidates[i];

            if (!IsValidCandidate(current))
                continue;

            if (FindWindow(current.WindowStartSample, windowCount) >= 0)
                continue;

            int selectedIndex = -1;
            bool foundStrictCandidate = false;

            for (int j = 0; j < candidateCount; j++)
            {
                PitchCandidate candidate = candidates[j];

                if (candidate.WindowStartSample != current.WindowStartSample ||
                    !IsValidCandidate(candidate))
                {
                    continue;
                }

                bool passesThreshold =
                    candidate.Cmnd <= YinPitchEstimator.YIN_THRESHOLD;

                if (passesThreshold)
                {
                    // Предпочитаем первый минимум ниже порога:
                    // наименьший Lag.

                    if (!foundStrictCandidate ||
                        candidate.Lag < candidates[selectedIndex].Lag)
                    {
                        selectedIndex = j;
                        foundStrictCandidate = true;
                    }
                }
                else if (!foundStrictCandidate)
                {
                    // Если строгого кандидата нет,
                    // сохраняем минимум с лучшим CMND.

                    if (selectedIndex < 0 ||
                        candidate.Cmnd < candidates[selectedIndex].Cmnd)
                    {
                        selectedIndex = j;
                    }
                }
            }

            if (selectedIndex < 0)
                continue;

            PitchCandidate selected = candidates[selectedIndex];

            _windowStarts[windowCount] =
                selected.WindowStartSample;

            _windowFrequencies[windowCount] =
                selected.FrequencyHz;

            _windowCmnd[windowCount] =
                selected.Cmnd;

            _windowPassedThreshold[windowCount] =
                selected.Cmnd <= YinPitchEstimator.YIN_THRESHOLD;

            windowCount++;
        }

        if (windowCount == 0)
            return false;


        // 2. Сравниваем частоты между окнами.

        int bestGroupCount = 0;
        int bestStrictCount = 0;
        float bestAverageCmnd = float.MaxValue;
        float bestFrequency = 0f;

        for (int seedIndex = 0; seedIndex < windowCount; seedIndex++)
        {
            float seedFrequency = _windowFrequencies[seedIndex];

            int groupCount = 0;
            int strictCount = 0;

            float cmndSum = 0f;

            double weightedLogFrequency = 0.0;
            double totalWeight = 0.0;

            for (int i = 0; i < windowCount; i++)
            {
                float frequency = _windowFrequencies[i];

                if (!AreFrequenciesClose(seedFrequency, frequency))
                    continue;

                groupCount++;
                cmndSum += _windowCmnd[i];

                if (_windowPassedThreshold[i])
                    strictCount++;

                // Используем логарифмическое среднее частот.

                double weight = 1.0 / (0.05 + _windowCmnd[i]);

                weightedLogFrequency +=
                    Mathf.Log(frequency, 2f) * weight;

                totalWeight += weight;
            }

            if (groupCount == 0 || totalWeight <= 0.0)
                continue;

            float currentSupportRatio =
                groupCount / (float)totalWindowCount;

            float minimumSupport =
                totalWindowCount == 1
                    ? 1f
                    : MIN_WINDOW_SUPPORT_RATIO;

            if (currentSupportRatio < minimumSupport)
                continue;

            float currentAverageCmnd = cmndSum / groupCount;

            float currentFrequency = Mathf.Pow(
                2f,
                (float)(weightedLogFrequency / totalWeight)
            );

            // Сначала сравниваем количество поддерживающих окон,
            // затем число кандидатов, прошедших строгий порог,
            // затем среднее CMND.

            bool isBetter =
                strictCount > bestStrictCount ||
                (strictCount == bestStrictCount &&
                 groupCount > bestGroupCount) ||
                (strictCount == bestStrictCount &&
                 groupCount == bestGroupCount &&
                 currentAverageCmnd < bestAverageCmnd);

            if (isBetter)
            {
                bestGroupCount = groupCount;
                bestStrictCount = strictCount;
                bestAverageCmnd = currentAverageCmnd;
                bestFrequency = currentFrequency;
            }
        }

        if (bestGroupCount == 0)
            return false;

        // Не позволяем слабым кандидатам
        // формировать итоговую Root Note.

        int requiredStrictWindows = Mathf.CeilToInt(
            bestGroupCount * 0.5f
        );

        if (bestStrictCount < requiredStrictWindows)
        {
            Debug.LogWarning(
                "[PitchAggregator] Недостаточно достоверных окон | " +
                $"Strong: {bestStrictCount}/{bestGroupCount} | " +
                $"Average CMND: {bestAverageCmnd:F3}"
            );

            return false;
        }

        selectedFrequency = bestFrequency;
        averageCmnd = bestAverageCmnd;
        supportingWindows = bestGroupCount;
        supportRatio = bestGroupCount / (float)totalWindowCount;

        return true;
    }


    private bool IsValidCandidate(PitchCandidate candidate)
    {
        return
            candidate.FrequencyHz > 0f &&
            !float.IsNaN(candidate.FrequencyHz) &&
            !float.IsInfinity(candidate.FrequencyHz) &&
            candidate.Lag > 0f &&
            candidate.Cmnd >= 0f &&
            !float.IsNaN(candidate.Cmnd) &&
            !float.IsInfinity(candidate.Cmnd);
    }


    private bool AreFrequenciesClose(float a, float b)
    {
        float cents = Mathf.Abs(
            1200f * Mathf.Log(a / b, 2f)
        );

        return cents <= FREQUENCY_TOLERANCE_CENTS;
    }


    private int FindWindow(int windowStart, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (_windowStarts[i] == windowStart)
                return i;
        }

        return -1;
    }


    private void EnsureCapacity(int capacity)
    {
        if (_windowStarts.Length >= capacity)
            return;

        _windowStarts = new int[capacity];
        _windowFrequencies = new float[capacity];
        _windowCmnd = new float[capacity];
        _windowPassedThreshold = new bool[capacity];
    }
}