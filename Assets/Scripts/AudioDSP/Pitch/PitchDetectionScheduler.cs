using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

/// <summary>
/// Единая очередь Root Note Analysis.
/// Все запросы выполняются последовательно: одновременно работает только один анализ.
/// Вызывать Enqueue необходимо из главного потока Unity.
/// </summary>
public static class PitchDetectionScheduler
{
    public const int MAX_CONCURRENT_ANALYSES = 1;

    private readonly struct Request
    {
        public readonly AudioClip Clip;
        public readonly CancellationToken CancellationToken;
        public readonly AwaitableCompletionSource<PitchDetectionResult> Completion;

        public Request(
            AudioClip clip,
            CancellationToken cancellationToken,
            AwaitableCompletionSource<PitchDetectionResult> completion)
        {
            Clip = clip;
            CancellationToken = cancellationToken;
            Completion = completion;
        }
    }

    private static readonly Queue<Request> _requests = new();
    private static bool _isProcessing;

    public static bool IsProcessing => _isProcessing;
    public static int PendingRequestCount => _requests.Count;

    /// <summary>
    /// Добавляет анализ AudioClip в общую очередь и возвращает Awaitable с результатом.
    /// Awaitable каждого запроса должен быть ожидаем только один раз.
    /// </summary>
    public static Awaitable<PitchDetectionResult> Enqueue(
        AudioClip clip,
        CancellationToken cancellationToken = default)
    {
        AwaitableCompletionSource<PitchDetectionResult> completion = new();
        Awaitable<PitchDetectionResult> awaitable = completion.Awaitable;

        if (clip == null)
        {
            PitchDetectionResult failed = PitchDetectionResult.Failed;
            completion.SetResult(failed);
            return awaitable;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            completion.TrySetCanceled();
            return awaitable;
        }

        _requests.Enqueue(
            new Request(clip, cancellationToken, completion)
        );

        StartProcessorIfNeeded();
        return awaitable;
    }

    private static void StartProcessorIfNeeded()
    {
        if (_isProcessing)
            return;

        _isProcessing = true;
        ProcessQueueAsync();
    }

    private static async void ProcessQueueAsync()
    {
        try
        {
            while (_requests.Count > 0)
            {
                Request request = _requests.Dequeue();

                // Запрос мог устареть, пока ожидал своей очереди.
                if (request.CancellationToken.IsCancellationRequested)
                {
                    request.Completion.TrySetCanceled();
                    continue;
                }

                try
                {
                    PitchDetectionResult result =
                        await AudioPitchDetector.AnalyzeAsync(
                            request.Clip,
                            request.CancellationToken
                        );

                    if (request.CancellationToken.IsCancellationRequested)
                    {
                        request.Completion.TrySetCanceled();
                    }
                    else
                    {
                        request.Completion.TrySetResult(result);
                    }
                }
                catch (OperationCanceledException)
                {
                    request.Completion.TrySetCanceled();
                }
                catch (Exception exception)
                {
                    request.Completion.TrySetException(exception);
                }
            }
        }
        finally
        {
            _isProcessing = false;

            // На случай, если запрос был добавлен в момент завершения обработки.
            if (_requests.Count > 0)
                StartProcessorIfNeeded();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _requests.Clear();
        _isProcessing = false;
    }
}
