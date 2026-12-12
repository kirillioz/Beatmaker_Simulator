
using System;
using UnityEngine;

/// <summary>
/// Анализирует AudioClip и пытается определить его основную ноту.
/// YIN используется для итогового определения.
/// FFT пока работает как независимый диагностический инструмент.
/// </summary>
public static class AudioPitchDetector
{
    private const int WINDOW_SIZE = 16384;
    private const int HOP_SIZE = 8192;

    private const int CANDIDATES_PER_WINDOW = 16;
    private const int SPECTRUM_PEAKS_TO_LOG = 8;

    private const float MIN_SIGNAL_RMS = 0.00001f;

    private const int DEFAULT_NOTE = MidiHelper.DEFAULT_NOTE;

    private static readonly YinPitchEstimator _yinEstimator = new();
    private static readonly PitchCandidateAggregator _aggregator = new();
    private static readonly SpectrumPitchEstimator _spectrumEstimator = new();

    private static readonly float[] _monoBuffer = new float[WINDOW_SIZE];

    private static readonly float[] _spectrumPeakFrequencies =
        new float[SPECTRUM_PEAKS_TO_LOG];

    private static readonly float[] _spectrumPeakMagnitudes =
        new float[SPECTRUM_PEAKS_TO_LOG];

    private static readonly PitchCandidate[] _windowCandidates =
        new PitchCandidate[CANDIDATES_PER_WINDOW];

    private static PitchCandidate[] _allCandidates =
        Array.Empty<PitchCandidate>();

    private static float[] _interleavedBuffer =
        Array.Empty<float>();


    /// <summary>
    /// Пытается определить основную ноту AudioClip.
    /// Возвращает false, если достоверно определить ноту не удалось.
    /// </summary>
    public static bool TryDetectPitch(AudioClip clip, out int detectedNote)
    {
        detectedNote = DEFAULT_NOTE;

        if (clip == null)
        {
            Debug.LogWarning("[PitchDetector] AudioClip is null.");
            return false;
        }

        if (clip.frequency <= 0 || clip.channels <= 0)
        {
            Debug.LogWarning("[PitchDetector] Некорректные параметры AudioClip.");
            return false;
        }

        if (clip.samples < WINDOW_SIZE)
        {
            Debug.LogWarning(
                $"[PitchDetector] Слишком короткий семпл. " +
                $"Нужно минимум {WINDOW_SIZE} samples, " +
                $"получено {clip.samples}."
            );

            return false;
        }

        int windowCount = GetWindowCount(clip.samples);

        EnsureCandidateCapacity(windowCount * CANDIDATES_PER_WINDOW);

        int totalCandidateCount = 0;

        Debug.Log(
            $"[PitchDetector] Начало анализа | " +
            $"Clip: {clip.name} | " +
            $"Length: {clip.length:F3}s | " +
            $"Frequency: {clip.frequency}Hz | " +
            $"Channels: {clip.channels} | " +
            $"Windows: {windowCount}"
        );


        // Анализируем каждое окно семпла.
        for (int windowIndex = 0; windowIndex < windowCount; windowIndex++)
        {
            int windowStartSample =
                GetWindowStartSample(windowIndex, windowCount, clip.samples);

            // Читаем AudioClip, преобразуем в mono и вычисляем RMS.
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

            // Не анализируем участки с практически отсутствующим сигналом.
            if (rms < MIN_SIGNAL_RMS)
            {
                Debug.LogWarning(
                    $"[PitchDetector] Window {windowIndex + 1} | " +
                    $"Слишком низкий RMS: {rms:F8}"
                );

                continue;
            }


            // -----------------------------------------------------
            // 1. YIN ANALYSIS
            // -----------------------------------------------------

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


            // -----------------------------------------------------
            // 2. FFT ANALYSIS
            // -----------------------------------------------------

            int spectrumPeakCount =
                _spectrumEstimator.AnalyzeWindow(
                    _monoBuffer,
                    clip.frequency,
                    _spectrumPeakFrequencies,
                    _spectrumPeakMagnitudes
                );


            // Выводим основные спектральные пики.
            for (int i = 0; i < spectrumPeakCount; i++)
            {
                float peakFrequency = _spectrumPeakFrequencies[i];
                float peakMagnitude = _spectrumPeakMagnitudes[i];

                float midiValue =
                    69f * 1f +
                    12f * Mathf.Log(peakFrequency / 440f, 2f);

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


            // Выводим предполагаемую фундаментальную частоту FFT.
            // Это диагностика: результат пока не участвует в выборе ноты.
            if (_spectrumEstimator.HasFundamentalEstimate)
            {
                float fftFrequency =
                    _spectrumEstimator.EstimatedFundamentalFrequency;

                float fftMidiValue =
                    69f + 12f * Mathf.Log(fftFrequency / 440f, 2f);

                int fftNote = Mathf.Clamp(
                    Mathf.RoundToInt(fftMidiValue),
                    MidiHelper.MIN_NOTE_INDEX,
                    MidiHelper.MAX_NOTE_INDEX
                );

                Debug.Log(
                    $"[FFT-F0] Window {windowIndex + 1} | " +
                    $"Frequency: {fftFrequency:F2} Hz | " +
                    $"Note: {MidiHelper.GetNoteName(fftNote)} | " +
                    $"Harmonic Score: {_spectrumEstimator.HarmonicScore:F3} | " +
                    $"Harmonics: {_spectrumEstimator.SupportedHarmonics} | " +
                    $"Odd Harmonics: {_spectrumEstimator.SupportedOddHarmonics} | " +
                    $"Fundamental Amplitude: " +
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


        // ---------------------------------------------------------
        // 3. YIN CANDIDATE AGGREGATION
        // ---------------------------------------------------------

        if (totalCandidateCount == 0)
        {
            Debug.LogWarning(
                "[PitchDetector] Не удалось получить кандидатов YIN."
            );

            return false;
        }

        if (!_aggregator.TryAggregate(
                _allCandidates,
                totalCandidateCount,
                windowCount,
                out float selectedFrequency,
                out float averageCmnd,
                out int supportingWindows,
                out float supportRatio))
        {
            Debug.LogWarning(
                $"[PitchDetector] Не найден надёжный период | " +
                $"Candidates: {totalCandidateCount} | " +
                $"Windows: {windowCount}"
            );

            return false;
        }


        // ---------------------------------------------------------
        // 4. FREQUENCY TO MIDI NOTE
        // ---------------------------------------------------------

        float midiNoteValue =
            69f + 12f * Mathf.Log(selectedFrequency / 440f, 2f);

        detectedNote = Mathf.Clamp(
            Mathf.RoundToInt(midiNoteValue),
            MidiHelper.MIN_NOTE_INDEX,
            MidiHelper.MAX_NOTE_INDEX
        );


        Debug.Log(
            $"[PitchDetector] Успешное определение ноты | " +
            $"Note: {MidiHelper.GetNoteName(detectedNote)} | " +
            $"Frequency: {selectedFrequency:F2} Hz | " +
            $"Average CMND: {averageCmnd:F3} | " +
            $"Supporting Windows: {supportingWindows}/{windowCount} | " +
            $"Support: {supportRatio:P1}"
        );

        return true;
    }


    /// <summary>
    /// Вычисляет количество окон с перекрытием 50%.
    /// </summary>
    private static int GetWindowCount(int sampleCount)
    {
        if (sampleCount < WINDOW_SIZE)
            return 0;

        int remainingSamples = sampleCount - WINDOW_SIZE;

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
            return sampleCount - WINDOW_SIZE;

        return windowIndex * HOP_SIZE;
    }


    /// <summary>
    /// Читает участок AudioClip, сводит каналы в mono,
    /// удаляет DC offset и рассчитывает RMS.
    /// </summary>
    private static bool TryReadMonoWindow(
        AudioClip clip,
        int startSample,
        out float rms)
    {
        rms = 0f;

        int channels = clip.channels;
        int requiredBufferSize = WINDOW_SIZE * channels;

        if (_interleavedBuffer.Length != requiredBufferSize)
        {
            _interleavedBuffer = new float[requiredBufferSize];
        }

        bool readSuccessful =
            clip.GetData(_interleavedBuffer, startSample);

        if (!readSuccessful)
            return false;


        // Сводим все каналы в один mono-сигнал.
        for (int i = 0; i < WINDOW_SIZE; i++)
        {
            float sampleSum = 0f;

            for (int channel = 0; channel < channels; channel++)
            {
                int sampleIndex = i * channels + channel;
                sampleSum += _interleavedBuffer[sampleIndex];
            }

            _monoBuffer[i] = sampleSum / channels;
        }


        // Вычисляем среднее значение сигнала для удаления DC offset.
        float mean = 0f;

        for (int i = 0; i < WINDOW_SIZE; i++)
        {
            mean += _monoBuffer[i];
        }

        mean /= WINDOW_SIZE;


        // Удаляем DC offset и одновременно вычисляем RMS.
        double squaredSum = 0.0;

        for (int i = 0; i < WINDOW_SIZE; i++)
        {
            float sample = _monoBuffer[i] - mean;

            _monoBuffer[i] = sample;

            squaredSum += sample * sample;
        }

        rms = Mathf.Sqrt((float)(squaredSum / WINDOW_SIZE));

        return true;
    }


    /// <summary>
    /// Увеличивает буфер кандидатов, если семпл содержит больше окон.
    /// </summary>
    private static void EnsureCandidateCapacity(int requiredCapacity)
    {
        if (_allCandidates.Length >= requiredCapacity)
            return;

        Array.Resize(
            ref _allCandidates,
            requiredCapacity
        );
    }
}
