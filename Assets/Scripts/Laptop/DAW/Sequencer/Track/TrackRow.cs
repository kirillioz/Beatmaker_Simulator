using System;
using System.Threading;
using UnityEngine;


[RequireComponent(typeof(TrackAudioPlayer))]
[RequireComponent(typeof(TrackSampleLoader))]
public class TrackRow : MonoBehaviour
{
    [SerializeField] private int _trackIndex;
    [SerializeField] private TrackGridUI _gridUI;
    [SerializeField] private TrackControlsUI _controlsUI;
    [SerializeField] private TrackSettings _trackSettings = new TrackSettings();

    private CancellationTokenSource _pitchAnalysisCancellation;
    private int _sampleRequestId;

    private TrackAudioPlayer _audioPlayer;
    private TrackSampleLoader _sampleLoader;

    public bool IsMuted { get; private set; } = false;
    public bool IsSolo { get; private set; } = false;
    public bool IsAudible { get; private set; } = true;

    public TrackSettings Settings => _trackSettings;
    public TrackControlsUI Controls => _controlsUI;
    public int TrackIndex => _trackIndex;
    public AudioClip CurrentClip => _audioPlayer != null ? _audioPlayer.CurrentClip : null;
    public string CurrentSampleName => _audioPlayer != null ? _audioPlayer.CurrentSampleName : string.Empty;

    private void Awake()
    {
        _trackIndex = transform.GetSiblingIndex();
        _audioPlayer = GetComponent<TrackAudioPlayer>();
        _sampleLoader = GetComponent<TrackSampleLoader>();

        if (_controlsUI == null) _controlsUI = GetComponentInChildren<TrackControlsUI>(true);
        if (_gridUI == null) _gridUI = GetComponentInChildren<TrackGridUI>(true);

        if (_gridUI != null) _gridUI.OnStepToggled += HandleStepToggle;
    }

    private void Start()
    {
        if (PatternManager.Instance != null)
        {
            UpdateSteps(PatternManager.Instance.CurrentPattern);
        }
        _audioPlayer.ApplySettings(_trackSettings);
    }

    private void OnEnable()
    {
        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnPatternSelected += UpdateSteps;
            PatternManager.Instance.OnStepCountChanged += HandleStepCountChanged;
        }

        SequencerScrollUI.OnStepScrolled += SetScrollOffset;

        DAWMetronome.OnStepScheduled += OnStepScheduled;
        DAWMetronome.OnStepTick += OnVisualStepTick;
        DAWTransportController.OnPlayStopped += HandleTransportStopped;

        if (_controlsUI != null)
        {
            _controlsUI.OnMuteClicked += ToggleMute;
            _controlsUI.OnSoloClicked += ToggleSolo;
            _controlsUI.OnSampleNameClicked += OpenChannelSettings;
            _controlsUI.OnPanChanged += SetPan;
            _controlsUI.OnVolumeChanged += SetVolume;
            _controlsUI.OnOptionsClicked += HandleOptionsClicked;
        }
    }

    private void OnDisable()
    {
        CancelPitchAnalysis();

        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnPatternSelected -= UpdateSteps;
            PatternManager.Instance.OnStepCountChanged -= HandleStepCountChanged;
        }

        SequencerScrollUI.OnStepScrolled -= SetScrollOffset;

        DAWMetronome.OnStepScheduled -= OnStepScheduled;
        DAWMetronome.OnStepTick -= OnVisualStepTick;
        DAWTransportController.OnPlayStopped -= HandleTransportStopped;

        if (_controlsUI != null)
        {
            _controlsUI.OnMuteClicked -= ToggleMute;
            _controlsUI.OnSoloClicked -= ToggleSolo;
            _controlsUI.OnSampleNameClicked -= OpenChannelSettings;
            _controlsUI.OnPanChanged -= SetPan;
            _controlsUI.OnVolumeChanged -= SetVolume;
            _controlsUI.OnOptionsClicked -= HandleOptionsClicked;
        }
    }

    // --- Управление состоянием Mute / Solo ---

    public void ToggleMute()
    {
        IsMuted = !IsMuted;
        if (_controlsUI != null) _controlsUI.SetMuteVisual(IsMuted);
        TrackManager.Instance?.EvaluateAudibility();
    }

    public void ToggleSolo()
    {
        TrackManager.Instance?.HandleTrackSoloRequested(this);
    }

    public void SetSoloStateSilently(bool isSolo)
    {
        IsSolo = isSolo;
        if (_controlsUI != null) _controlsUI.SetSoloVisual(IsSolo);
    }

    public void SetAudibleState(bool isAudible)
    {
        IsAudible = isAudible;
        _audioPlayer.SetAudibleState(isAudible);
    }

    // --- Управление настройками звука (DTO) ---

    public void ApplySettings(TrackSettings sourceSettings)
    {
        if (sourceSettings == null) return;

        _trackSettings.CopyFrom(sourceSettings);
        _audioPlayer.ApplySettings(_trackSettings);

        if (_controlsUI != null)
        {
            _controlsUI.SetVolumeKnob(_trackSettings.outVolume);
            _controlsUI.SetPanKnob(_trackSettings.pan);
        }
    }

    public void SetMixerChannel(int channelIndex)
    {
        _trackSettings.mixerChannel = channelIndex;

        if (_audioPlayer != null)
        {
            _audioPlayer.SetMixerChannel(channelIndex);
        }
    }

    public void SetRootNote(int newNote)
    {
        _trackSettings.rootNote = newNote;

        if (_audioPlayer != null)
        {
            _audioPlayer.SetRootNote(newNote);
        }

        // PlayImmediate();
    }

    public void SetVolume(float volume)
    {
        _trackSettings.outVolume = volume;
        _audioPlayer.SetVolume(volume);

        _controlsUI.SetVolumeKnob(volume);

        if (ChannelSettingsUI.Instance != null && ChannelSettingsUI.Instance.CurrentTrack == this)
        {
            ChannelSettingsUI.Instance?.UpdateVolumeVisual(volume);
        }
    }

    public void SetPan(float pan)
    {
        _trackSettings.pan = pan;
        _audioPlayer.SetPan(pan);
    }

    public void SetPitch(float semitones)
    {
        _trackSettings.pitch = semitones;
        _audioPlayer.SetPitch(semitones);
    }

    public void SetStart(float start)
    {
        _trackSettings.start = Mathf.Clamp01(start);
        _audioPlayer.ApplySettings(_trackSettings);
    }

    public void SetLength(float length)
    {
        _trackSettings.length = Mathf.Clamp01(length);
        _audioPlayer.ApplySettings(_trackSettings);
    }

    // --- Метроном и аудио-поток (Zero GC) ---

    private void OnStepScheduled(int stepIndex, double scheduledDspTime)
    {
        var pattern = PatternManager.Instance?.CurrentPattern;
        if (pattern != null && pattern.GetStep(_trackIndex, stepIndex))
        {
            _audioPlayer.PlayScheduled(scheduledDspTime);
        }
    }

    private void OnVisualStepTick(int stepIndex)
    {
        // Не моргаем, если трек заглушен (Mute или Solo на другом треке)
        if (!IsAudible) return;

        var pattern = PatternManager.Instance?.CurrentPattern;
        if (pattern != null && pattern.GetStep(_trackIndex, stepIndex))
        {
            if (_gridUI != null) _gridUI.FlashStep(stepIndex);
            if (_controlsUI != null) _controlsUI.FlashLed();
        }
    }

    private void HandleTransportStopped()
    {
        // При нажатии STOP или пробела глушим все играющие голоса
        _audioPlayer.StopAll();
    }

    public void PlayImmediate()
    {
        if (!IsAudible) return;
        _audioPlayer.PlayImmediate();
        if (_controlsUI != null) _controlsUI.FlashLed();
    }

    // --- Загрузка сэмплов ---

    public void SetupSample(BrowserNode node)
    {
        if (node == null) return;

        // Отменяем предыдущий анализ и делаем его результат устаревшим.
        CancelPitchAnalysis();

        int requestId = _sampleRequestId;

        _sampleLoader.LoadSample(
            node,
            _audioPlayer,
            _controlsUI,
            loadedClip =>
            {
                if (loadedClip == null ||
                    requestId != _sampleRequestId)
                {
                    return;
                }

                if (ChannelSettingsUI.Instance != null &&
                    ChannelSettingsUI.Instance.CurrentTrack == this)
                {
                    ChannelSettingsUI.Instance.UpdateSampleNameVisual(this);
                }

                AnalyzeRootNoteAsync(loadedClip, requestId);
            }
        );
    }

    private async void AnalyzeRootNoteAsync(
    AudioClip clip,
    int requestId)
    {
        if (clip == null || requestId != _sampleRequestId)
            return;

        CancellationTokenSource cancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                Application.exitCancellationToken
            );

        _pitchAnalysisCancellation = cancellation;

        try
        {
            PitchDetectionResult result =
                await AudioPitchDetector.AnalyzeAsync(
                    clip,
                    cancellation.Token
                );

            // Не применяем результат от старого сэмпла.
            if (this == null ||
                cancellation.IsCancellationRequested ||
                requestId != _sampleRequestId ||
                _audioPlayer == null ||
                _audioPlayer.CurrentClip != clip)
            {
                return;
            }

            if (result.Success)
            {
                _trackSettings.detectedRootNote = result.Note;

                SetRootNote(result.Note);
            }

            if (ChannelSettingsUI.Instance != null &&
                ChannelSettingsUI.Instance.CurrentTrack == this)
            {
                ChannelSettingsUI.Instance.UpdateSampleNameVisual(this);
            }
        }
        catch (OperationCanceledException)
        {
            // Отмена — штатная ситуация при замене сэмпла.
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            if (_pitchAnalysisCancellation == cancellation)
            {
                _pitchAnalysisCancellation = null;
            }

            cancellation.Dispose();
        }
    }

    private void CancelPitchAnalysis()
    {
        _sampleRequestId++;

        if (_pitchAnalysisCancellation == null)
            return;

        _pitchAnalysisCancellation.Cancel();

        // Dispose выполнится в finally самого анализа.
        _pitchAnalysisCancellation = null;
    }

    public void SetupFromExistingClip(AudioClip clip, string sampleName)
    {
        if (clip == null) return;

        CancelPitchAnalysis();

        _audioPlayer.SetClip(clip, sampleName, isOwnedInstance: false);

        if (_controlsUI != null)
            _controlsUI.SetSampleName(sampleName);

        if (ChannelSettingsUI.Instance != null &&
            ChannelSettingsUI.Instance.CurrentTrack == this)
        {
            ChannelSettingsUI.Instance.UpdateSampleNameVisual(this);
        }
    }

    // --- Сетка шагов и UI ---

    public void UpdateSteps(PatternData pattern)
    {
        if (pattern == null || _gridUI == null) return;
        _gridUI.UpdateGrid(pattern.StepCount, pattern, _trackIndex);
    }

    private void HandleStepToggle(int stepIndex, bool state)
    {
        PatternManager.Instance?.CurrentPattern?.SetStep(_trackIndex, stepIndex, state);
    }

    public void SetScrollOffset(float normalizedScroll)
    {
        if (_gridUI != null) _gridUI.SetScrollOffset(normalizedScroll);
    }

    public void SetTrackIndex(int newIndex)
    {
        _trackIndex = newIndex;
    }

    public void SetReversed(bool reversed)
    {
        _trackSettings.isReversed = reversed;
        _audioPlayer.ApplySettings(_trackSettings);
    }

    public void ClearSteps()
    {
        PatternManager.Instance?.CurrentPattern?.ClearTrackSteps(_trackIndex);
        UpdateSteps(PatternManager.Instance?.CurrentPattern);
    }

    private void HandleStepCountChanged(int newStepCount)
    {
        UpdateSteps(PatternManager.Instance?.CurrentPattern);
    }

    private void OpenChannelSettings()
    {
        ChannelSettingsUI.Instance?.ToggleForTrack(this);
    }

    private void HandleOptionsClicked(RectTransform anchor)
    {
        TrackContextMenuUI.Instance?.Open(this, anchor);
    }

    /// Сброс состояния дорожки при возврате в пул объектов
    public void ResetTrackState()
    {
        CancelPitchAnalysis();

        // Закрываем окно настроек, если оно было открыто
        if (ChannelSettingsUI.Instance != null && ChannelSettingsUI.Instance.CurrentTrack == this)
        {
            ChannelSettingsUI.Instance.Close();
        }

        IsMuted = false;
        IsSolo = false;
        IsAudible = true;

        if (_controlsUI != null)
        {
            _controlsUI.SetMuteVisual(false);
            _controlsUI.SetSoloVisual(false);
            _controlsUI.SetSampleName("Empty");
        }

        _trackSettings = new TrackSettings();
        _audioPlayer.StopAll();
        _audioPlayer.ApplySettings(_trackSettings);
        _audioPlayer.SetClip(null, string.Empty);
    }
}