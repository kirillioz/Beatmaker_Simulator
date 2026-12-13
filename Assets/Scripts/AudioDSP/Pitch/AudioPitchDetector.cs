using System;
using System.Threading;
using UnityEngine;

public static class AudioPitchDetector
{
    /// <summary>
    /// Асинхронно анализирует AudioClip.
    ///
    /// Чтение AudioClip выполняется на главном потоке.
    /// YIN, FFT и агрегация выполняются в фоновом потоке.
    /// Между окнами анализа проходит минимум один кадр.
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
            // Читаем и обрабатываем окна по очереди.

            for (int windowIndex = 0;
                 windowIndex < windowCount;
                 windowIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Не блокируем текущий кадр чтением следующего окна.

                await Awaitable.NextFrameAsync(cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                int startSample =
                    sampleAnalyzer.GetWindowStartSample(
                        windowIndex,
                        sampleCount
                    );

                // AudioClip.GetData вызывается только на главном потоке.

                bool readSuccessful =
                    sampleAnalyzer.TryReadMonoWindow(
                        clip,
                        startSample,
                        monoBuffer,
                        out float rms
                    );

                if (!readSuccessful)
                    continue;

                if (rms < PitchAnalysisSession.MIN_SIGNAL_RMS)
                    continue;

                // Тяжёлая обработка уходит в ThreadPool.

                await Awaitable.BackgroundThreadAsync();

                cancellationToken.ThrowIfCancellationRequested();

                session.AnalyzeWindow(
                    monoBuffer,
                    sampleRate,
                    startSample,
                    cancellationToken
                );

                // Возвращаемся в Unity main thread.

                await Awaitable.MainThreadAsync();
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Финальная агрегация также выполняется в фоне.

            await Awaitable.BackgroundThreadAsync();

            cancellationToken.ThrowIfCancellationRequested();

            PitchDetectionResult result =
                session.Complete(cancellationToken);

            await Awaitable.MainThreadAsync();

            return result;
        }
        catch
        {
            // Даже при отмене или исключении возвращаемся
            // на главный поток перед передачей ошибки вызывающему коду.

            await Awaitable.MainThreadAsync();

            throw;
        }
    }
}