using System;
using System.Threading;
using Unity.Profiling;
using UnityEngine;

public static class AudioPitchDetector
{
    // Минимальный интервал между началами чтения соседних окон.
    // При значении 0.05 сек целевая частота составляет примерно 20 окон в секунду.
    private const double MIN_WINDOW_INTERVAL_SECONDS = 0.05d;
    private const int MAX_ANALYSIS_WINDOWS = 32;

    private static readonly ProfilerMarker ReadWindowMarker =
        new("PitchDetection.ReadAudioWindow");

    private static readonly ProfilerMarker PreprocessMarker =
        new("PitchDetection.PreprocessMonoRMS");

    private static readonly ProfilerMarker AnalyzeWindowMarker =
        new("PitchDetection.YIN_FFT");

    private static readonly ProfilerMarker CompleteMarker =
        new("PitchDetection.Aggregation");

    /// <summary>
    /// Асинхронно анализирует AudioClip.
    /// AudioClip.GetData выполняется на главном потоке.
    /// Downmix, RMS, YIN, FFT и агрегация выполняются в фоновом потоке.
    /// </summary>
    public static async Awaitable<PitchDetectionResult> AnalyzeAsync(
        AudioClip clip,
        CancellationToken cancellationToken = default)
    {
        if (clip == null)
            return PitchDetectionResult.Failed;

        if (clip.frequency <= 0 || clip.channels <= 0)
            return PitchDetectionResult.Failed;

        int sampleCount = clip.samples;
        int sampleRate = clip.frequency;

        AudioSampleAnalyzer sampleAnalyzer = new();
        int availableWindows = sampleAnalyzer.GetWindowCount(sampleCount);
        int windowCount = Math.Min(availableWindows, MAX_ANALYSIS_WINDOWS);

        if (windowCount <= 0)
            return PitchDetectionResult.Failed;

        PitchAnalysisSession session = new();
        float[] monoBuffer = new float[AudioSampleAnalyzer.WINDOW_SIZE];

        // Время, к которому должно начаться следующее окно.
        double nextWindowStartTime = Time.realtimeSinceStartupAsDouble;

        try
        {
            for (int windowIndex = 0;
                 windowIndex < windowCount;
                 windowIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (windowIndex > 0)
                {
                    await WaitForNextWindowAsync(
                        nextWindowStartTime,
                        cancellationToken
                    );
                }

                cancellationToken.ThrowIfCancellationRequested();

                // Spread a bounded number of windows across long clips.
                int sourceWindow = windowCount <= 1 ? 0 :
                    (int)((long)windowIndex * (availableWindows - 1) / (windowCount - 1));
                int startSample = sampleAnalyzer.GetWindowStartSample(
                    sourceWindow,
                    sampleCount
                );

                bool readSuccessful;
                float[] interleavedBuffer;
                int channelCount;

                // Unity API: чтение AudioClip остаётся на главном потоке.
                using (ReadWindowMarker.Auto())
                {
                    readSuccessful = sampleAnalyzer.TryReadInterleavedWindow(
                        clip,
                        startSample,
                        out interleavedBuffer,
                        out channelCount
                    );
                }

                if (!readSuccessful)
                {
                    // Сохраняем интервал между целевыми началами окон.
                    nextWindowStartTime += MIN_WINDOW_INTERVAL_SECONDS;
                    continue;
                }

                // Чистые вычисления выполняются в фоне.
                await Awaitable.BackgroundThreadAsync();
                cancellationToken.ThrowIfCancellationRequested();

                float rms;

                using (PreprocessMarker.Auto())
                {
                    rms = sampleAnalyzer.ConvertToMonoAndMeasure(
                        interleavedBuffer,
                        channelCount,
                        monoBuffer
                    );
                }

                if (rms >= PitchAnalysisSession.MIN_SIGNAL_RMS)
                {
                    using (AnalyzeWindowMarker.Auto())
                    {
                        session.AnalyzeWindow(
                            monoBuffer,
                            sampleRate,
                            startSample,
                            cancellationToken
                        );
                    }
                }

                await Awaitable.MainThreadAsync();

                // Важно: интервал отсчитывается от предыдущего целевого старта,
                // а не добавляется заново после окончания вычислений.
                nextWindowStartTime += MIN_WINDOW_INTERVAL_SECONDS;
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Итоговая агрегация также выполняется в фоне.
            await Awaitable.BackgroundThreadAsync();
            cancellationToken.ThrowIfCancellationRequested();

            PitchDetectionResult result;

            using (CompleteMarker.Auto())
            {
                result = session.Complete(cancellationToken);
            }

            await Awaitable.MainThreadAsync();
            return result;
        }
        catch
        {
            // Вызывающий код получает исключение на главном потоке Unity.
            await Awaitable.MainThreadAsync();
            throw;
        }
    }

    private static async Awaitable WaitForNextWindowAsync(
        double targetTime,
        CancellationToken cancellationToken)
    {
        while (Time.realtimeSinceStartupAsDouble < targetTime)
        {
            await Awaitable.NextFrameAsync(cancellationToken);
        }
    }
}
