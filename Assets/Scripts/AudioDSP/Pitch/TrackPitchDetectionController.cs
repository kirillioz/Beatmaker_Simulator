using System;
using System.Threading;
using UnityEngine;

/// <summary>
/// Управляет анализом Root Note для одной дорожки.
/// Не является MonoBehaviour и не требует отдельного компонента в Prefab.
/// </summary>
public sealed class TrackPitchDetectionController
{
    private readonly TrackAudioPlayer _audioPlayer;
    private readonly Action<RootNoteDetectionState> _onStateChanged;
    private readonly Action<int> _onRootNoteDetected;

    private CancellationTokenSource _analysisCancellation;
    private int _requestId;

    public RootNoteDetectionState State { get; private set; }
        = RootNoteDetectionState.Idle;

    public TrackPitchDetectionController(
        TrackAudioPlayer audioPlayer,
        Action<RootNoteDetectionState> onStateChanged,
        Action<int> onRootNoteDetected)
    {
        _audioPlayer = audioPlayer;
        _onStateChanged = onStateChanged;
        _onRootNoteDetected = onRootNoteDetected;
    }

    /// <summary>
    /// Ставит анализ нового клипа в общую очередь. Предыдущий запрос отменяется.
    /// Вызывать из главного потока Unity.
    /// </summary>
    public void Start(AudioClip clip)
    {
        Cancel();

        if (clip == null)
        {
            SetState(RootNoteDetectionState.NotFound);
            return;
        }

        int requestId = _requestId;

        CancellationTokenSource cancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                Application.exitCancellationToken
            );

        _analysisCancellation = cancellation;

        SetState(RootNoteDetectionState.Detecting);
        RunAnalysisAsync(clip, requestId, cancellation);
    }

    /// <summary>
    /// Отменяет текущий анализ и сбрасывает статус.
    /// Dispose источника выполняется в finally завершившейся задачи.
    /// </summary>
    public void Cancel()
    {
        _requestId++;

        CancellationTokenSource cancellation = _analysisCancellation;
        _analysisCancellation = null;

        if (cancellation != null)
            cancellation.Cancel();

        SetState(RootNoteDetectionState.Idle);
    }

    /// <summary>
    /// Ручной выбор Root Note снимает состояние NOT FOUND.
    /// </summary>
    public void ClearNotFound()
    {
        if (State == RootNoteDetectionState.NotFound)
            SetState(RootNoteDetectionState.Idle);
    }

    /// <summary>
    /// Восстанавливает итог анализа при клонировании дорожки.
    /// Повторный анализ не запускается.
    /// </summary>
    public void RestoreResultState(RootNoteDetectionState resultState)
    {
        // Не позволяем перезаписать состояние активного анализа.
        if (_analysisCancellation != null ||
            State == RootNoteDetectionState.Detecting)
        {
            return;
        }

        // Восстанавливаем только завершённые результаты.
        if (resultState != RootNoteDetectionState.Detected &&
            resultState != RootNoteDetectionState.NotFound)
        {
            return;
        }

        SetState(resultState);
    }

    private async void RunAnalysisAsync(
        AudioClip clip,
        int requestId,
        CancellationTokenSource cancellation)
    {
        try
        {
            PitchDetectionResult result =
                await PitchDetectionScheduler.Enqueue(
                    clip,
                    cancellation.Token
                );

            if (!IsCurrentRequest(requestId, clip, cancellation))
                return;

            if (result.Success)
            {
                _onRootNoteDetected?.Invoke(result.Note);
                SetState(RootNoteDetectionState.Detected);
            }
            else
            {
                SetState(RootNoteDetectionState.NotFound);
            }
        }
        catch (OperationCanceledException)
        {
            // Нормальная ситуация при замене сэмпла или отключении дорожки.
        }
        catch (Exception exception)
        {
            if (IsCurrentRequest(requestId, clip, cancellation))
            {
                Debug.LogException(exception);
                SetState(RootNoteDetectionState.NotFound);
            }
        }
        finally
        {
            if (_analysisCancellation == cancellation)
                _analysisCancellation = null;

            cancellation.Dispose();
        }
    }

    private bool IsCurrentRequest(
        int requestId,
        AudioClip clip,
        CancellationTokenSource cancellation)
    {
        return
            requestId == _requestId &&
            _analysisCancellation == cancellation &&
            !cancellation.IsCancellationRequested &&
            _audioPlayer != null &&
            _audioPlayer.CurrentClip == clip;
    }

    private void SetState(RootNoteDetectionState newState)
    {
        if (State == newState)
            return;

        State = newState;
        _onStateChanged?.Invoke(newState);
    }
}
