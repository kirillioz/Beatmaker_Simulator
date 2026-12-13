using System;
using System.Threading;
using UnityEngine;

public static class AudioPitchDetector
{
    //  оличество кадров между чтением и анализом соседних окон.
    // Ѕольшее значение снижает пиковую нагрузку, но увеличивает врем€ анализа.
    private const int FRAMES_BETWEEN_WINDOWS = 2;

    /// <summary>
    /// јсинхронно анализирует AudioClip.
    /// „тение AudioClip выполн€етс€ на главном потоке.
    /// YIN, FFT и агрегаци€ выполн€ютс€ в фоновом потоке.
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
        int windowCount = sampleAnalyzer.GetWindowCount(sampleCount);

        if (windowCount <= 0)
            return PitchDetectionResult.Failed;

        PitchAnalysisSession session = new();

        float[] monoBuffer =
            new float[AudioSampleAnalyzer.WINDOW_SIZE];

        try
        {
            for (int windowIndex = 0;
                 windowIndex < windowCount;
                 windowIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // –азносим окна по кадрам, чтобы не создавать пик нагрузки.
                for (int frame = 0; frame < FRAMES_BETWEEN_WINDOWS; frame++)
                {
                    await Awaitable.NextFrameAsync(cancellationToken);
                }

                cancellationToken.ThrowIfCancellationRequested();

                int startSample = sampleAnalyzer.GetWindowStartSample(
                    windowIndex,
                    sampleCount
                );

                // AudioClip.GetData разрешЄн только на главном потоке.
                bool readSuccessful = sampleAnalyzer.TryReadMonoWindow(
                    clip,
                    startSample,
                    monoBuffer,
                    out float rms
                );

                if (!readSuccessful || rms < PitchAnalysisSession.MIN_SIGNAL_RMS)
                    continue;

                // “олько численные вычислени€ уход€т в ThreadPool.
                await Awaitable.BackgroundThreadAsync();

                cancellationToken.ThrowIfCancellationRequested();

                session.AnalyzeWindow(
                    monoBuffer,
                    sampleRate,
                    startSample,
                    cancellationToken
                );

                await Awaitable.MainThreadAsync();
            }

            cancellationToken.ThrowIfCancellationRequested();

            // ‘инальна€ агрегаци€ также выполн€етс€ в фоне.
            await Awaitable.BackgroundThreadAsync();

            cancellationToken.ThrowIfCancellationRequested();

            PitchDetectionResult result = session.Complete(cancellationToken);

            await Awaitable.MainThreadAsync();
            return result;
        }
        catch
        {
            // ¬ызывающий код получает исключение уже на главном потоке.
            await Awaitable.MainThreadAsync();
            throw;
        }
    }
}
