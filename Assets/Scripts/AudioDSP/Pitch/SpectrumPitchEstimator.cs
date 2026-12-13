using Mathf = PitchMath;
using UnityEngine;

public class SpectrumPitchEstimator
{
    private const float MIN_FREQUENCY = 20f;
    private const float MAX_FREQUENCY = 1000f;

    private const int MAX_PEAKS = 8;
    private const int MAX_HARMONICS = 16;
    private const int MAX_CANDIDATE_DIVISOR = 8;
    private const int MAX_FUNDAMENTAL_CANDIDATES = 64;

    private const float MIN_PEAK_RELATIVE_MAGNITUDE = 0.005f;
    private const float MIN_HARMONIC_MAGNITUDE = 0.005f;
    private const float MIN_FUNDAMENTAL_MAGNITUDE = 0.02f;

    // Допуск между ожидаемой гармоникой и реальным спектральным пиком.
    // Сравниваем частоты в центах, а не разрешаем целый соседний FFT-бин.
    private const float HARMONIC_TOLERANCE_CENTS = 45f;

    private const float CANDIDATE_TOLERANCE_CENTS = 20f;

    private float[] _real = new float[0];
    private float[] _imaginary = new float[0];
    private float[] _magnitudes = new float[0];

    private readonly float[] _fundamentalCandidates =
        new float[MAX_FUNDAMENTAL_CANDIDATES];

    public bool HasFundamentalEstimate { get; private set; }

    public float EstimatedFundamentalFrequency { get; private set; }

    public float HarmonicScore { get; private set; }

    public float FundamentalRelativeAmplitude { get; private set; }

    public int SupportedHarmonics { get; private set; }

    public int SupportedOddHarmonics { get; private set; }


    /// <summary>
    /// Выполняет FFT и оценивает фундаментальную частоту
    /// по фактическим частотам обнаруженных спектральных пиков.
    /// </summary>
    public int AnalyzeWindow(
        float[] monoSamples,
        int sampleRate,
        float[] peakFrequencies,
        float[] relativeMagnitudes)
    {
        ResetResult();

        if (monoSamples == null ||
            peakFrequencies == null ||
            relativeMagnitudes == null ||
            sampleRate <= 0 ||
            monoSamples.Length < 4)
        {
            return 0;
        }

        int size = monoSamples.Length;

        // FFT требует размер массива, являющийся степенью двойки.
        if ((size & (size - 1)) != 0)
            return 0;

        int peakCapacity = Mathf.Min(
            MAX_PEAKS,
            Mathf.Min(
                peakFrequencies.Length,
                relativeMagnitudes.Length
            )
        );

        if (peakCapacity == 0)
            return 0;

        EnsureBuffers(size);

        // 1. Применяем окно Hann.

        for (int i = 0; i < size; i++)
        {
            float hann =
                0.5f - 0.5f * Mathf.Cos(
                    2f * Mathf.PI * i / (size - 1)
                );

            _real[i] = monoSamples[i] * hann;
            _imaginary[i] = 0f;
        }

        // 2. Выполняем FFT.

        PerformFFT(size);

        // 3. Рассчитываем амплитудный спектр.

        int spectrumLength = size / 2 + 1;
        float maximumMagnitude = 0f;

        for (int bin = 0; bin < spectrumLength; bin++)
        {
            float magnitude = Mathf.Sqrt(
                _real[bin] * _real[bin] +
                _imaginary[bin] * _imaginary[bin]
            );

            _magnitudes[bin] = magnitude;

            if (magnitude > maximumMagnitude)
                maximumMagnitude = magnitude;
        }

        if (maximumMagnitude <= 0.0000001f)
            return 0;

        // 4. Находим локальные спектральные пики.

        float frequencyResolution =
            sampleRate / (float)size;

        int minBin = Mathf.Max(
            1,
            Mathf.CeilToInt(
                MIN_FREQUENCY / frequencyResolution
            )
        );

        int maxBin = Mathf.Min(
            spectrumLength - 2,
            Mathf.FloorToInt(
                MAX_FREQUENCY / frequencyResolution
            )
        );

        int peakCount = CollectPeaks(
            minBin,
            maxBin,
            frequencyResolution,
            maximumMagnitude,
            peakFrequencies,
            relativeMagnitudes,
            peakCapacity
        );

        // 5. Ищем фундаментальную частоту по гармонической структуре.

        EstimateFundamental(
            peakFrequencies,
            relativeMagnitudes,
            peakCount
        );

        return peakCount;
    }


    /// <summary>
    /// Собирает локальные спектральные максимумы
    /// по убыванию амплитуды.
    /// </summary>
    private int CollectPeaks(
        int minBin,
        int maxBin,
        float frequencyResolution,
        float maximumMagnitude,
        float[] peakFrequencies,
        float[] relativeMagnitudes,
        int capacity)
    {
        int peakCount = 0;

        for (int bin = minBin + 1; bin < maxBin; bin++)
        {
            float previous = _magnitudes[bin - 1];
            float current = _magnitudes[bin];
            float next = _magnitudes[bin + 1];

            if (current <= previous || current < next)
                continue;

            // Логарифмическая параболическая интерполяция.
            float left = Mathf.Log(previous + 0.000000001f);
            float center = Mathf.Log(current + 0.000000001f);
            float right = Mathf.Log(next + 0.000000001f);

            float denominator =
                left - 2f * center + right;

            float offset = 0f;

            if (Mathf.Abs(denominator) > 0.000001f)
            {
                offset =
                    0.5f * (left - right) / denominator;

                offset = Mathf.Clamp(offset, -0.5f, 0.5f);
            }

            float frequency =
                (bin + offset) * frequencyResolution;

            float relativeMagnitude =
                current / maximumMagnitude;

            if (relativeMagnitude < MIN_PEAK_RELATIVE_MAGNITUDE)
                continue;

            InsertPeak(
                frequency,
                relativeMagnitude,
                peakFrequencies,
                relativeMagnitudes,
                ref peakCount,
                capacity
            );
        }

        return peakCount;
    }


    /// <summary>
    /// Формирует кандидатов F0 из найденных пиков
    /// и проверяет соответствие их гармоникам.
    /// </summary>
    private void EstimateFundamental(
        float[] peakFrequencies,
        float[] relativeMagnitudes,
        int peakCount)
    {
        int candidateCount = 0;

        for (int i = 0; i < peakCount; i++)
        {
            if (relativeMagnitudes[i] <
                MIN_PEAK_RELATIVE_MAGNITUDE)
            {
                continue;
            }

            float peakFrequency = peakFrequencies[i];

            // Спектральный пик может быть фундаментом
            // или одной из его гармоник.
            for (int divisor = 1;
                 divisor <= MAX_CANDIDATE_DIVISOR;
                 divisor++)
            {
                float candidateFrequency =
                    peakFrequency / divisor;

                if (candidateFrequency < MIN_FREQUENCY ||
                    candidateFrequency > MAX_FREQUENCY)
                {
                    continue;
                }

                AddUniqueCandidate(
                    candidateFrequency,
                    ref candidateCount
                );
            }
        }

        float bestScore = -1f;
        float bestFrequency = 0f;
        float bestFundamentalAmplitude = 0f;

        int bestSupportedHarmonics = 0;
        int bestOddHarmonics = 0;

        for (int i = 0; i < candidateCount; i++)
        {
            float candidateFrequency =
                _fundamentalCandidates[i];

            EvaluateCandidate(
                candidateFrequency,
                peakFrequencies,
                relativeMagnitudes,
                peakCount,
                out float score,
                out float fundamentalAmplitude,
                out int supportedHarmonics,
                out int oddHarmonics
            );

            bool isBetter =
                score > bestScore ||
                (Mathf.Approximately(score, bestScore) &&
                 supportedHarmonics > bestSupportedHarmonics) ||
                (Mathf.Approximately(score, bestScore) &&
                 supportedHarmonics == bestSupportedHarmonics &&
                 fundamentalAmplitude > bestFundamentalAmplitude);

            if (!isBetter)
                continue;

            bestScore = score;
            bestFrequency = candidateFrequency;

            bestFundamentalAmplitude =
                fundamentalAmplitude;

            bestSupportedHarmonics =
                supportedHarmonics;

            bestOddHarmonics = oddHarmonics;
        }

        // Для FFT-результата требуем:
        // 1. Наличие самого фундаментального пика.
        // 2. Наличие хотя бы одной дополнительной гармоники.
        //
        // Это не позволяет принять слабую субгармонику
        // за основную частоту только из-за совпадения пиков.

        if (bestFrequency <= 0f ||
            bestFundamentalAmplitude < MIN_FUNDAMENTAL_MAGNITUDE ||
            bestSupportedHarmonics < 2)
        {
            return;
        }

        HasFundamentalEstimate = true;

        EstimatedFundamentalFrequency = bestFrequency;
        HarmonicScore = bestScore;

        FundamentalRelativeAmplitude =
            bestFundamentalAmplitude;

        SupportedHarmonics = bestSupportedHarmonics;
        SupportedOddHarmonics = bestOddHarmonics;
    }


    /// <summary>
    /// Оценивает кандидата по его гармоникам.
    /// Подтверждение происходит по частоте реального пика,
    /// а не по амплитуде произвольного соседнего FFT-бина.
    /// </summary>
    private void EvaluateCandidate(
        float candidateFrequency,
        float[] peakFrequencies,
        float[] relativeMagnitudes,
        int peakCount,
        out float score,
        out float fundamentalAmplitude,
        out int supportedHarmonics,
        out int oddHarmonics)
    {
        score = 0f;
        fundamentalAmplitude = 0f;
        supportedHarmonics = 0;
        oddHarmonics = 0;

        int maxHarmonic = Mathf.Min(
            MAX_HARMONICS,
            Mathf.FloorToInt(
                MAX_FREQUENCY / candidateFrequency
            )
        );

        if (maxHarmonic < 2)
            return;

        float weightedAmplitudeSum = 0f;
        float totalWeight = 0f;

        int possibleOddHarmonics =
            (maxHarmonic + 1) / 2;

        for (int harmonic = 1;
             harmonic <= maxHarmonic;
             harmonic++)
        {
            float expectedFrequency =
                candidateFrequency * harmonic;

            float weight =
                1f / Mathf.Sqrt(harmonic);

            totalWeight += weight;

            if (!TryFindPeakNearFrequency(
                    expectedFrequency,
                    peakFrequencies,
                    relativeMagnitudes,
                    peakCount,
                    out float relativeAmplitude))
            {
                continue;
            }

            if (relativeAmplitude < MIN_HARMONIC_MAGNITUDE)
                continue;

            supportedHarmonics++;

            weightedAmplitudeSum +=
                relativeAmplitude * weight;

            if (harmonic == 1)
            {
                fundamentalAmplitude =
                    relativeAmplitude;
            }

            if (harmonic % 2 == 1)
            {
                oddHarmonics++;
            }
        }

        if (totalWeight <= 0f)
            return;

        float weightedStrength =
            weightedAmplitudeSum / totalWeight;

        float harmonicCoverage =
            supportedHarmonics / (float)maxHarmonic;

        float oddSupportRatio =
            possibleOddHarmonics > 0
                ? oddHarmonics / (float)possibleOddHarmonics
                : 0f;

        // Это ранжирующий показатель, а не вероятность.
        score =
            weightedStrength * 0.50f +
            fundamentalAmplitude * 0.35f +
            harmonicCoverage * 0.10f +
            oddSupportRatio * 0.05f;
    }


    /// <summary>
    /// Ищет реальный спектральный пик рядом с ожидаемой гармоникой.
    /// Выбирается ближайший пик в пределах допуска по центам.
    /// </summary>
    private bool TryFindPeakNearFrequency(
        float expectedFrequency,
        float[] peakFrequencies,
        float[] relativeMagnitudes,
        int peakCount,
        out float relativeAmplitude)
    {
        relativeAmplitude = 0f;

        if (expectedFrequency < MIN_FREQUENCY ||
            expectedFrequency > MAX_FREQUENCY)
        {
            return false;
        }

        float bestDifferenceCents = float.MaxValue;
        int bestPeakIndex = -1;

        for (int i = 0; i < peakCount; i++)
        {
            float peakFrequency = peakFrequencies[i];

            if (peakFrequency <= 0f)
                continue;

            float differenceCents = Mathf.Abs(
                1200f * Mathf.Log(
                    peakFrequency / expectedFrequency,
                    2f
                )
            );

            if (differenceCents > HARMONIC_TOLERANCE_CENTS)
                continue;

            if (differenceCents < bestDifferenceCents)
            {
                bestDifferenceCents = differenceCents;
                bestPeakIndex = i;
            }
        }

        if (bestPeakIndex < 0)
            return false;

        relativeAmplitude =
            relativeMagnitudes[bestPeakIndex];

        return true;
    }


    /// <summary>
    /// Добавляет уникального кандидата F0.
    /// </summary>
    private void AddUniqueCandidate(
        float frequency,
        ref int candidateCount)
    {
        for (int i = 0; i < candidateCount; i++)
        {
            float differenceCents = Mathf.Abs(
                1200f * Mathf.Log(
                    frequency / _fundamentalCandidates[i],
                    2f
                )
            );

            if (differenceCents <= CANDIDATE_TOLERANCE_CENTS)
                return;
        }

        if (candidateCount >= MAX_FUNDAMENTAL_CANDIDATES)
            return;

        _fundamentalCandidates[candidateCount] = frequency;
        candidateCount++;
    }


    /// <summary>
    /// Сохраняет пики в порядке убывания амплитуды.
    /// </summary>
    private void InsertPeak(
        float frequency,
        float magnitude,
        float[] frequencies,
        float[] magnitudes,
        ref int count,
        int capacity)
    {
        int insertIndex = 0;

        while (
            insertIndex < count &&
            magnitudes[insertIndex] >= magnitude)
        {
            insertIndex++;
        }

        if (insertIndex >= capacity)
            return;

        int lastIndex = Mathf.Min(
            count,
            capacity - 1
        );

        for (int i = lastIndex; i > insertIndex; i--)
        {
            frequencies[i] = frequencies[i - 1];
            magnitudes[i] = magnitudes[i - 1];
        }

        frequencies[insertIndex] = frequency;
        magnitudes[insertIndex] = magnitude;

        if (count < capacity)
            count++;
    }


    private void EnsureBuffers(int size)
    {
        if (_real.Length == size)
            return;

        _real = new float[size];
        _imaginary = new float[size];
        _magnitudes = new float[size / 2 + 1];
    }


    private void ResetResult()
    {
        HasFundamentalEstimate = false;

        EstimatedFundamentalFrequency = 0f;
        HarmonicScore = 0f;
        FundamentalRelativeAmplitude = 0f;

        SupportedHarmonics = 0;
        SupportedOddHarmonics = 0;
    }


    /// <summary>
    /// Итеративный Radix-2 Cooley-Tukey FFT.
    /// </summary>
    private void PerformFFT(int size)
    {
        // Bit-reversal permutation.

        int j = 0;

        for (int i = 1; i < size; i++)
        {
            int bit = size >> 1;

            while ((j & bit) != 0)
            {
                j ^= bit;
                bit >>= 1;
            }

            j ^= bit;

            if (i < j)
            {
                float tempReal = _real[i];

                _real[i] = _real[j];
                _real[j] = tempReal;

                float tempImaginary = _imaginary[i];

                _imaginary[i] = _imaginary[j];
                _imaginary[j] = tempImaginary;
            }
        }

        // Butterfly stages.

        for (int length = 2; length <= size; length <<= 1)
        {
            float angle = -2f * Mathf.PI / length;

            float stepReal = Mathf.Cos(angle);
            float stepImaginary = Mathf.Sin(angle);

            int halfLength = length >> 1;

            for (int start = 0; start < size; start += length)
            {
                float weightReal = 1f;
                float weightImaginary = 0f;

                for (int k = 0; k < halfLength; k++)
                {
                    int evenIndex = start + k;
                    int oddIndex = evenIndex + halfLength;

                    float oddReal =
                        _real[oddIndex] * weightReal -
                        _imaginary[oddIndex] * weightImaginary;

                    float oddImaginary =
                        _real[oddIndex] * weightImaginary +
                        _imaginary[oddIndex] * weightReal;

                    float evenReal = _real[evenIndex];
                    float evenImaginary = _imaginary[evenIndex];

                    _real[evenIndex] = evenReal + oddReal;
                    _imaginary[evenIndex] =
                        evenImaginary + oddImaginary;

                    _real[oddIndex] = evenReal - oddReal;
                    _imaginary[oddIndex] =
                        evenImaginary - oddImaginary;

                    float nextWeightReal =
                        weightReal * stepReal -
                        weightImaginary * stepImaginary;

                    float nextWeightImaginary =
                        weightReal * stepImaginary +
                        weightImaginary * stepReal;

                    weightReal = nextWeightReal;
                    weightImaginary = nextWeightImaginary;
                }
            }
        }
    }
}
