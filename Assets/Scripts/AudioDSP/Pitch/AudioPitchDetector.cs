
using System;
using UnityEngine;

/// <summary>
/// Определяет основную частоту аудиосэмпла
/// с помощью YIN и спектрального анализа FFT.
///
/// YIN анализирует периодичность сигнала во временной области.
/// FFT анализирует гармоническую структуру в частотной области.
///
/// При согласии алгоритмов используется объединённый результат.
/// При подтверждённой октавной неоднозначности допускается выбор YIN.
/// Если YIN не проходит проверку, используется FFT fallback.
/// </summary>
public static class AudioPitchDetector
{
    // Размер одного анализируемого окна.
    private const int WINDOW_SIZE = 16384;

    // Смещение между окнами: перекрытие 50%.
    private const int HOP_SIZE = 8192;

    // Максимальное количество кандидатов YIN на одно окно.
    private const int CANDIDATES_PER_WINDOW = 16;

    // Количество спектральных пиков для диагностики.
    private const int SPECTRUM_PEAKS_TO_LOG = 8;

    // Минимальная громкость окна.
    private const float MIN_SIGNAL_RMS = 0.00001f;

    // Допустимое расхождение между YIN и FFT.
    private const float METHOD_AGREEMENT_TOLERANCE_CENTS = 50f;

    // Допуск при проверке октавной неоднозначности.
    private const float OCTAVE_TOLERANCE_CENTS = 50f;

    // Минимальная доля окон с устойчивым результатом FFT.
    private const float MIN_SPECTRUM_SUPPORT_RATIO = 0.5f;

    // Минимальная доля окон с устойчивым результатом YIN.
    private const float MIN_YIN_SUPPORT_RATIO = 0.5f;

    private const float SPECTRUM_FREQUENCY_TOLERANCE_CENTS = 45f;

    private const int DEFAULT_NOTE = MidiHelper.DEFAULT_NOTE;


    // ---------------------------------------------------------
    // ESTIMATORS
    // ---------------------------------------------------------

    private static readonly YinPitchEstimator _yinEstimator = new();

    private static readonly PitchCandidateAggregator _aggregator = new();

    private static readonly SpectrumPitchEstimator _spectrumEstimator = new();


    // ---------------------------------------------------------
    // WORKING BUFFERS
    // ---------------------------------------------------------

    private static readonly float[] _monoBuffer =
        new float[WINDOW_SIZE];

    private static readonly PitchCandidate[] _windowCandidates =
        new PitchCandidate[CANDIDATES_PER_WINDOW];

    private static readonly float[] _spectrumPeakFrequencies =
        new float[SPECTRUM_PEAKS_TO_LOG];

    private static readonly float[] _spectrumPeakMagnitudes =
        new float[SPECTRUM_PEAKS_TO_LOG];


    // Все кандидаты YIN из анализируемых окон.
    private static PitchCandidate[] _allCandidates =
        Array.Empty<PitchCandidate>();

    // Исходный многоканальный буфер AudioClip.
    private static float[] _interleavedBuffer =
        Array.Empty<float>();


    // Результаты FFT для каждого окна.
    private static float[] _spectrumWindowFrequencies =
        Array.Empty<float>();

    private static float[] _spectrumWindowScores =
        Array.Empty<float>();

    private static float[] _spectrumWindowRatios =
        Array.Empty<float>();


    // =========================================================
    // MAIN DETECTION
    // =========================================================

    public static bool TryDetectPitch(
        AudioClip clip,
        out int detectedNote)
    {
        detectedNote = DEFAULT_NOTE;

        // 1. Проверяем AudioClip.

        if (clip == null)
        {
            Debug.LogWarning(
                "[PitchDetector] AudioClip is null."
            );

            return false;
        }

        if (clip.frequency <= 0 || clip.channels <= 0)
        {
            Debug.LogWarning(
                "[PitchDetector] Некорректные параметры AudioClip."
            );

            return false;
        }

        if (clip.samples < WINDOW_SIZE)
        {
            Debug.LogWarning(
                "[PitchDetector] Слишком короткий сэмпл | " +
                $"Нужно минимум {WINDOW_SIZE} samples | " +
                $"Получено: {clip.samples}"
            );

            return false;
        }


        // 2. Подготавливаем окна и рабочие буферы.

        int windowCount = GetWindowCount(clip.samples);

        EnsureCandidateCapacity(
            windowCount * CANDIDATES_PER_WINDOW
        );

        EnsureSpectrumCapacity(windowCount);


        int totalCandidateCount = 0;

        int spectrumEstimateCount = 0;

        int analyzedWindowCount = 0;


        Debug.Log(
            "[PitchDetector] Начало анализа | " +
            $"Clip: {clip.name} | " +
            $"Length: {clip.length:F3}s | " +
            $"Frequency: {clip.frequency}Hz | " +
            $"Channels: {clip.channels} | " +
            $"Windows: {windowCount}"
        );


        // =====================================================
        // 3. ANALYZE WINDOWS
        // =====================================================

        for (int windowIndex = 0;
             windowIndex < windowCount;
             windowIndex++)
        {
            int windowStartSample = GetWindowStartSample(
                windowIndex,
                windowCount,
                clip.samples
            );


            // ---------------------------------------------
            // READ AUDIO
            // ---------------------------------------------

            if (!TryReadMonoWindow(
                    clip,
                    windowStartSample,
                    out float rms))
            {
                Debug.LogWarning(
                    $"[PitchDetector] Window {windowIndex + 1} | " +
                    "Не удалось прочитать данные."
                );

                continue;
            }

            // Не анализируем слишком тихие окна.

            if (rms < MIN_SIGNAL_RMS)
            {
                Debug.LogWarning(
                    $"[PitchDetector] Window {windowIndex + 1} | " +
                    $"Слишком низкий RMS: {rms:F8}"
                );

                continue;
            }

            analyzedWindowCount++;


            // =============================================
            // 3.1 YIN ANALYSIS
            // =============================================

            int windowCandidateCount =
                _yinEstimator.AnalyzeWindow(
                    _monoBuffer,
                    clip.frequency,
                    windowStartSample,
                    _windowCandidates
                );


            Debug.Log(
                $"[YIN] Window {windowIndex + 1} | " +
                $"Start: {windowStartSample} | " +
                $"RMS: {rms:F6} | " +
                $"Candidates: {windowCandidateCount}"
            );


            // Сохраняем всех кандидатов текущего окна.

            for (int i = 0; i < windowCandidateCount; i++)
            {
                PitchCandidate candidate = _windowCandidates[i];

                Debug.Log(
                    $"[YIN-Candidate] Window {windowIndex + 1} | " +
                    $"Frequency: {candidate.FrequencyHz:F2} Hz | " +
                    $"Lag: {candidate.Lag:F2} | " +
                    $"CMND: {candidate.Cmnd:F3}"
                );

                _allCandidates[totalCandidateCount] = candidate;

                totalCandidateCount++;
            }


            // =============================================
            // 3.2 FFT ANALYSIS
            // =============================================

            int spectrumPeakCount =
                _spectrumEstimator.AnalyzeWindow(
                    _monoBuffer,
                    clip.frequency,
                    _spectrumPeakFrequencies,
                    _spectrumPeakMagnitudes
                );


            // Выводим найденные спектральные пики.

            for (int i = 0; i < spectrumPeakCount; i++)
            {
                float peakFrequency =
                    _spectrumPeakFrequencies[i];

                float peakMagnitude =
                    _spectrumPeakMagnitudes[i];

                float midiValue =
                    69f + 12f * Mathf.Log(
                        peakFrequency / 440f,
                        2f
                    );

                int noteIndex = Mathf.Clamp(
                    Mathf.RoundToInt(midiValue),
                    MidiHelper.MIN_NOTE_INDEX,
                    MidiHelper.MAX_NOTE_INDEX
                );

                Debug.Log(
                    $"[FFT-Peak] Window {windowIndex + 1} | " +
                    $"Peak: {i + 1} | " +
                    $"Frequency: {peakFrequency:F2} Hz | " +
                    $"Note: {MidiHelper.GetNoteName(noteIndex)} | " +
                    $"Amplitude: {peakMagnitude:P1}"
                );
            }


            // Если FFT смог определить фундаментальную частоту,
            // сохраняем её для дальнейшего сравнения между окнами.

            if (_spectrumEstimator.HasFundamentalEstimate)
            {
                float fftFrequency =
                    _spectrumEstimator.EstimatedFundamentalFrequency;

                _spectrumWindowFrequencies[spectrumEstimateCount] =
                    fftFrequency;

                _spectrumWindowScores[spectrumEstimateCount] =
                    _spectrumEstimator.HarmonicScore;

                _spectrumWindowRatios[spectrumEstimateCount] =
                    _spectrumEstimator.FundamentalRelativeAmplitude;

                spectrumEstimateCount++;


                float fftMidiValue =
                    69f + 12f * Mathf.Log(
                        fftFrequency / 440f,
                        2f
                    );

                int fftNote = Mathf.Clamp(
                    Mathf.RoundToInt(fftMidiValue),
                    MidiHelper.MIN_NOTE_INDEX,
                    MidiHelper.MAX_NOTE_INDEX
                );

                Debug.Log(
                    $"[FFT-F0] Window {windowIndex + 1} | " +
                    $"Frequency: {fftFrequency:F2} Hz | " +
                    $"Note: {MidiHelper.GetNoteName(fftNote)} | " +
                    $"Score: {_spectrumEstimator.HarmonicScore:F3} | " +
                    $"Harmonics: {_spectrumEstimator.SupportedHarmonics} | " +
                    $"Odd Harmonics: {_spectrumEstimator.SupportedOddHarmonics} | " +
                    $"Fundamental: " +
                    $"{_spectrumEstimator.FundamentalRelativeAmplitude:P1}"
                );
            }
            else
            {
                Debug.LogWarning(
                    $"[FFT-F0] Window {windowIndex + 1} | " +
                    "Fundamental frequency not estimated."
                );
            }
        }


        // =====================================================
        // 4. CHECK ANALYZED WINDOWS
        // =====================================================

        if (analyzedWindowCount == 0)
        {
            Debug.LogWarning(
                "[PitchDetector] Не найдено пригодных окон для анализа."
            );

            return false;
        }


        // =====================================================
        // 5. YIN AGGREGATION
        // =====================================================

        bool yinSuccess = false;

        float yinFrequency = 0f;

        float yinAverageCmnd = 1f;

        int yinSupportingWindows = 0;

        float yinSupportRatio = 0f;


        if (totalCandidateCount > 0)
        {
            yinSuccess = _aggregator.TryAggregate(
                _allCandidates,
                totalCandidateCount,
                analyzedWindowCount,
                out yinFrequency,
                out yinAverageCmnd,
                out yinSupportingWindows,
                out yinSupportRatio
            );
        }


        // =====================================================
        // 6. FFT AGGREGATION
        // =====================================================

        bool spectrumSuccess = TryAggregateSpectrum(
            spectrumEstimateCount,
            analyzedWindowCount,
            out float spectrumFrequency,
            out float spectrumAverageScore,
            out float spectrumAverageRatio,
            out int spectrumSupportingWindows,
            out float spectrumSupportRatio
        );


        Debug.Log(
            "[PitchDetector] Результаты методов | " +
            $"YIN: {(yinSuccess ? $"{yinFrequency:F2} Hz" : "Failed")} | " +
            $"FFT: {(spectrumSuccess ? $"{spectrumFrequency:F2} Hz" : "Failed")}"
        );


        // Если ни один алгоритм не получил надёжный результат,
        // автоматически назначать ноту нельзя.

        if (!yinSuccess && !spectrumSuccess)
        {
            Debug.LogWarning(
                "[PitchDetector] Оба алгоритма не смогли определить " +
                "надёжную фундаментальную частоту."
            );

            return false;
        }


        // =====================================================
        // 7. SELECT FINAL FREQUENCY
        // =====================================================

        float selectedFrequency;

        string detectionMethod;


        // -----------------------------------------------------
        // CASE 1: YIN + FFT SUCCESS
        // -----------------------------------------------------

        if (yinSuccess && spectrumSuccess)
        {
            float differenceCents = GetCentsDifference(
                yinFrequency,
                spectrumFrequency
            );


            // Если алгоритмы согласны, объединяем результаты
            // через геометрическое среднее.

            if (differenceCents <= METHOD_AGREEMENT_TOLERANCE_CENTS)
            {
                selectedFrequency = Mathf.Sqrt(
                    yinFrequency * spectrumFrequency
                );

                detectionMethod = "YIN + FFT";
            }
            else
            {
                // Проверяем, находится ли FFT примерно
                // на одну октаву выше результата YIN.

                float octaveRatioErrorCents = GetCentsDifference(
                    spectrumFrequency,
                    yinFrequency * 2f
                );

                bool fftIsOneOctaveAboveYin =
                    spectrumFrequency > yinFrequency &&
                    octaveRatioErrorCents <= OCTAVE_TOLERANCE_CENTS;


                // YIN должен пройти дополнительную проверку:
                // среднее CMND должно быть не выше порога,
                // а достаточное количество окон должно подтвердить результат.

                int requiredYinSupport = Mathf.Max(
                    1,
                    Mathf.CeilToInt(
                        analyzedWindowCount * MIN_YIN_SUPPORT_RATIO
                    )
                );

                bool yinHasStrongSupport =
                    yinAverageCmnd <= YinPitchEstimator.YIN_THRESHOLD &&
                    yinSupportingWindows >= requiredYinSupport;


                // Если FFT ошибся на октаву,
                // а YIN имеет достаточную поддержку,
                // доверяем результату YIN.

                if (fftIsOneOctaveAboveYin && yinHasStrongSupport)
                {
                    selectedFrequency = yinFrequency;

                    detectionMethod =
                        "YIN (FFT octave ambiguity resolved)";

                    Debug.LogWarning(
                        "[PitchDetector] Разрешена октавная неоднозначность | " +
                        $"YIN: {yinFrequency:F2} Hz | " +
                        $"FFT: {spectrumFrequency:F2} Hz | " +
                        $"Difference from octave: {octaveRatioErrorCents:F1} cents | " +
                        $"YIN CMND: {yinAverageCmnd:F3} | " +
                        $"YIN support: {yinSupportingWindows}/{analyzedWindowCount} | " +
                        "Выбираем YIN."
                    );
                }
                else
                {
                    // Если расхождение не удалось объяснить,
                    // не пытаемся угадать корневую ноту.

                    Debug.LogWarning(
                        "[PitchDetector] Конфликт оценщиков | " +
                        $"YIN: {yinFrequency:F2} Hz | " +
                        $"FFT: {spectrumFrequency:F2} Hz | " +
                        $"Difference: {differenceCents:F1} cents | " +
                        $"YIN CMND: {yinAverageCmnd:F3} | " +
                        $"YIN support: {yinSupportingWindows}/{analyzedWindowCount}"
                    );

                    return false;
                }
            }
        }


        // -----------------------------------------------------
        // CASE 2: ONLY YIN SUCCESS
        // -----------------------------------------------------

        else if (yinSuccess)
        {
            selectedFrequency = yinFrequency;

            detectionMethod = "YIN";
        }


        // -----------------------------------------------------
        // CASE 3: ONLY FFT SUCCESS
        // -----------------------------------------------------

        else
        {
            selectedFrequency = spectrumFrequency;

            detectionMethod = "FFT fallback";
        }


        // =====================================================
        // 8. FREQUENCY TO MIDI NOTE
        // =====================================================

        float midiNoteValue =
            69f + 12f * Mathf.Log(
                selectedFrequency / 440f,
                2f
            );

        detectedNote = Mathf.Clamp(
            Mathf.RoundToInt(midiNoteValue),
            MidiHelper.MIN_NOTE_INDEX,
            MidiHelper.MAX_NOTE_INDEX
        );


        // =====================================================
        // 9. FINAL RESULT
        // =====================================================

        string yinCmndLog = yinSuccess
            ? yinAverageCmnd.ToString("F3")
            : "N/A";

        Debug.Log(
            "[PitchDetector] Успешное определение ноты | " +
            $"Method: {detectionMethod} | " +
            $"Note: {MidiHelper.GetNoteName(detectedNote)} | " +
            $"Frequency: {selectedFrequency:F2} Hz | " +
            $"YIN CMND: {yinCmndLog} | " +
            $"YIN Support: {yinSupportingWindows}/{analyzedWindowCount} | " +
            $"FFT Support: {spectrumSupportingWindows}/{analyzedWindowCount} | " +
            $"FFT Score: {spectrumAverageScore:F3} | " +
            $"FFT Ratio: {spectrumAverageRatio:P1}"
        );

        return true;
    }


    // =========================================================
    // FFT AGGREGATION
    // =========================================================

    /// <summary>
    /// Объединяет FFT-оценки из разных окон.
    ///
    /// Частоты группируются с допуском 45 центов.
    /// Для успеха одна группа должна присутствовать
    /// минимум в половине анализируемых окон.
    /// </summary>
    private static bool TryAggregateSpectrum(
        int estimateCount,
        int totalWindowCount,
        out float selectedFrequency,
        out float averageScore,
        out float averageFundamentalRatio,
        out int supportingWindows,
        out float supportRatio)
    {
        selectedFrequency = 0f;
        averageScore = 0f;
        averageFundamentalRatio = 0f;
        supportingWindows = 0;
        supportRatio = 0f;

        if (estimateCount <= 0 || totalWindowCount <= 0)
            return false;

        estimateCount = Mathf.Min(
            estimateCount,
            _spectrumWindowFrequencies.Length
        );


        int bestGroupCount = 0;

        float bestAverageScore = 0f;

        float bestFrequency = 0f;

        float bestRatio = 0f;


        // Каждая частота становится центром проверки группы.

        for (int seedIndex = 0;
             seedIndex < estimateCount;
             seedIndex++)
        {
            float seedFrequency =
                _spectrumWindowFrequencies[seedIndex];

            int groupCount = 0;

            float scoreSum = 0f;

            float ratioSum = 0f;

            double weightedLogFrequency = 0.0;

            double totalWeight = 0.0;


            for (int i = 0; i < estimateCount; i++)
            {
                float currentFrequency =
                    _spectrumWindowFrequencies[i];

                float differenceCents = GetCentsDifference(
                    seedFrequency,
                    currentFrequency
                );

                if (differenceCents >
                    SPECTRUM_FREQUENCY_TOLERANCE_CENTS)
                {
                    continue;
                }


                float score = Mathf.Max(
                    0.001f,
                    _spectrumWindowScores[i]
                );

                float ratio = _spectrumWindowRatios[i];


                groupCount++;

                scoreSum += score;

                ratioSum += ratio;


                // Взвешенное логарифмическое среднее.
                // Более уверенные FFT-оценки влияют сильнее.

                weightedLogFrequency +=
                    Mathf.Log(currentFrequency, 2f) * score;

                totalWeight += score;
            }


            if (groupCount == 0 || totalWeight <= 0.0)
                continue;


            float currentAverageScore =
                scoreSum / groupCount;

            float aggregatedFrequency = Mathf.Pow(
                2f,
                (float)(weightedLogFrequency / totalWeight)
            );

            float currentRatio =
                ratioSum / groupCount;


            // Сначала выбираем группу с большим количеством окон.
            // При равном количестве предпочитаем более высокий score.

            bool isBetter =
                groupCount > bestGroupCount ||
                (groupCount == bestGroupCount &&
                 currentAverageScore > bestAverageScore);


            if (isBetter)
            {
                bestGroupCount = groupCount;

                bestAverageScore = currentAverageScore;

                bestFrequency = aggregatedFrequency;

                bestRatio = currentRatio;
            }
        }


        if (bestGroupCount == 0)
            return false;


        int requiredSupport = Mathf.Max(
            1,
            Mathf.CeilToInt(
                totalWindowCount * MIN_SPECTRUM_SUPPORT_RATIO
            )
        );


        if (bestGroupCount < requiredSupport)
        {
            Debug.LogWarning(
                "[FFT Aggregator] Недостаточная поддержка частоты | " +
                $"Support: {bestGroupCount}/{totalWindowCount} | " +
                $"Required: {requiredSupport}"
            );

            return false;
        }


        selectedFrequency = bestFrequency;

        averageScore = bestAverageScore;

        averageFundamentalRatio = bestRatio;

        supportingWindows = bestGroupCount;

        supportRatio =
            bestGroupCount / (float)totalWindowCount;

        return true;
    }


    // =========================================================
    // FREQUENCY HELPERS
    // =========================================================

    /// <summary>
    /// Возвращает расстояние между частотами в центах.
    /// </summary>
    private static float GetCentsDifference(
        float frequencyA,
        float frequencyB)
    {
        if (frequencyA <= 0f || frequencyB <= 0f)
            return float.MaxValue;

        return Mathf.Abs(
            1200f * Mathf.Log(
                frequencyA / frequencyB,
                2f
            )
        );
    }


    // =========================================================
    // WINDOW MANAGEMENT
    // =========================================================

    /// <summary>
    /// Рассчитывает количество окон с перекрытием 50%.
    /// </summary>
    private static int GetWindowCount(int sampleCount)
    {
        if (sampleCount < WINDOW_SIZE)
            return 0;

        int remainingSamples =
            sampleCount - WINDOW_SIZE;

        return 1 + Mathf.CeilToInt(
            remainingSamples / (float)HOP_SIZE
        );
    }


    /// <summary>
    /// Возвращает начало окна.
    /// Последнее окно выравнивается по концу AudioClip.
    /// </summary>
    private static int GetWindowStartSample(
        int windowIndex,
        int windowCount,
        int sampleCount)
    {
        if (windowIndex == windowCount - 1)
        {
            return sampleCount - WINDOW_SIZE;
        }

        return windowIndex * HOP_SIZE;
    }


    // =========================================================
    // AUDIO READING
    // =========================================================

    /// <summary>
    /// Читает окно AudioClip, преобразует его в Mono,
    /// удаляет DC offset и рассчитывает RMS.
    /// </summary>
    private static bool TryReadMonoWindow(
        AudioClip clip,
        int startSample,
        out float rms)
    {
        rms = 0f;

        if (clip == null ||
            clip.channels <= 0 ||
            clip.frequency <= 0)
        {
            return false;
        }


        int channels = clip.channels;

        int requiredBufferSize =
            WINDOW_SIZE * channels;


        if (_interleavedBuffer.Length != requiredBufferSize)
        {
            _interleavedBuffer =
                new float[requiredBufferSize];
        }


        // Читаем данные из AudioClip.

        bool readSuccessful =
            clip.GetData(
                _interleavedBuffer,
                startSample
            );

        if (!readSuccessful)
            return false;


        // -----------------------------------------------------
        // 1. MULTICHANNEL TO MONO
        // -----------------------------------------------------

        for (int i = 0; i < WINDOW_SIZE; i++)
        {
            float sampleSum = 0f;

            for (int channel = 0; channel < channels; channel++)
            {
                int sampleIndex =
                    i * channels + channel;

                sampleSum +=
                    _interleavedBuffer[sampleIndex];
            }

            _monoBuffer[i] =
                sampleSum / channels;
        }


        // -----------------------------------------------------
        // 2. REMOVE DC OFFSET
        // -----------------------------------------------------

        double meanSum = 0.0;

        for (int i = 0; i < WINDOW_SIZE; i++)
        {
            meanSum += _monoBuffer[i];
        }

        float mean = (float)(
            meanSum / WINDOW_SIZE
        );


        // -----------------------------------------------------
        // 3. CALCULATE RMS
        // -----------------------------------------------------

        double squaredSum = 0.0;

        for (int i = 0; i < WINDOW_SIZE; i++)
        {
            float sample =
                _monoBuffer[i] - mean;

            _monoBuffer[i] = sample;

            squaredSum += sample * sample;
        }


        rms = Mathf.Sqrt(
            (float)(squaredSum / WINDOW_SIZE)
        );

        return true;
    }


    // =========================================================
    // BUFFER MANAGEMENT
    // =========================================================

    /// <summary>
    /// Увеличивает буфер кандидатов YIN при необходимости.
    /// </summary>
    private static void EnsureCandidateCapacity(
        int requiredCapacity)
    {
        if (_allCandidates.Length >= requiredCapacity)
            return;

        Array.Resize(
            ref _allCandidates,
            requiredCapacity
        );
    }


    /// <summary>
    /// Подготавливает буферы FFT-агрегации.
    /// </summary>
    private static void EnsureSpectrumCapacity(
        int requiredCapacity)
    {
        if (_spectrumWindowFrequencies.Length >= requiredCapacity)
            return;


        Array.Resize(
            ref _spectrumWindowFrequencies,
            requiredCapacity
        );

        Array.Resize(
            ref _spectrumWindowScores,
            requiredCapacity
        );

        Array.Resize(
            ref _spectrumWindowRatios,
            requiredCapacity
        );
    }
}
