using UnityEngine;


[RequireComponent(typeof(TrackAudioPlayer))]
[RequireComponent(typeof(TrackSampleLoader))]
public class TrackRow : MonoBehaviour
{
    [SerializeField] private int _trackIndex;
    [SerializeField] private TrackGridUI _gridUI;
    [SerializeField] private TrackControlsUI _controlsUI;
    [SerializeField] private TrackSettings _trackSettings = new TrackSettings();

    private TrackPitchDetectionController _pitchDetectionController;

    public RootNoteDetectionState RootNoteStatus =>
        _pitchDetectionController != null
            ? _pitchDetectionController.State
            : RootNoteDetectionState.Idle;

    /// <summary>
    /// Уведомляет подписчиков об изменении состояния определения Root Note.
    /// </summary>
    public event System.Action<RootNoteDetectionState> RootNoteStatusChanged;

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

        _pitchDetectionController = new TrackPitchDetectionController(
            _audioPlayer,
            HandlePitchDetectionStateChanged,
            HandleRootNoteDetected
        );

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
        _sampleLoader?.CancelLoading();
        _pitchDetectionController?.Cancel();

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

        _pitchDetectionController?.ClearNotFound();
    }

    /// <summary>
    /// Восстанавливает итог Pitch Detection в клонированной дорожке.
    /// Не запускает повторный анализ аудиоклипа.
    /// </summary>
    public void RestoreRootNoteDetectionResult(
        RootNoteDetectionState resultState)
    {
        _pitchDetectionController?.RestoreResultState(resultState);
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

    public void ApplyEnvelopeSettings()
    {
        if (_audioPlayer != null) _audioPlayer.SetEnvelopes(_trackSettings);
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
        PatternTrackData track = pattern?.GetTrack(_trackIndex);
        if (track != null && track.IsMatrixMode)
        {
            double secondsPerTick = 60.0 / DAW_Bpm.CurrentBpm / PatternData.TICKS_PER_BEAT;
            int stepStart = stepIndex * PatternData.TICKS_PER_STEP;
            int stepEnd = stepStart + PatternData.TICKS_PER_STEP;
            for (int i = 0; i < track.NoteCount; i++)
            {
                NoteData note = track.GetNote(i);
                if (note.startTick < stepStart || note.startTick >= stepEnd || note.durationTicks <= 0) continue;
                double start = scheduledDspTime + (note.startTick - stepStart) * secondsPerTick;
                _audioPlayer.PlayNoteScheduled(note, start, note.durationTicks * secondsPerTick,
                    _trackSettings.samplePlaybackMode);
            }
            return;
        }
        if (pattern != null && pattern.GetStep(_trackIndex, stepIndex))
        {
            if (_trackSettings.samplePlaybackMode == SamplePlaybackMode.NoteLength)
                _audioPlayer.PlayStepScheduled(scheduledDspTime, 60.0 / DAW_Bpm.CurrentBpm / 4.0);
            else
                _audioPlayer.PlayScheduled(scheduledDspTime);
        }
    }

    private void OnVisualStepTick(int stepIndex)
    {
        // Не моргаем, если трек заглушен (Mute или Solo на другом треке)
        if (!IsAudible) return;

        var pattern = PatternManager.Instance?.CurrentPattern;
        PatternTrackData track = pattern?.GetTrack(_trackIndex);
        if (track != null && track.IsMatrixMode)
        {
            int start = stepIndex * PatternData.TICKS_PER_STEP;
            int end = start + PatternData.TICKS_PER_STEP;
            for (int i = 0; i < track.NoteCount; i++)
            {
                int tick = track.GetNote(i).startTick;
                if (tick >= start && tick < end)
                {
                    if (_controlsUI != null) _controlsUI.FlashLed();
                    break;
                }
            }
            return;
        }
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

        // Отменяем анализ предыдущего сэмпла сразу при новом запросе.
        _pitchDetectionController?.Cancel();

        _sampleLoader.LoadSample(
            node,
            _audioPlayer,
            _controlsUI,
            loadedClip =>
            {
                if (loadedClip == null)
                    return;

                if (ChannelSettingsUI.Instance != null &&
                    ChannelSettingsUI.Instance.CurrentTrack == this)
                {
                    ChannelSettingsUI.Instance.UpdateSampleNameVisual(this);
                }

                _pitchDetectionController?.Start(loadedClip);
            }
        );
    }

    private void HandlePitchDetectionStateChanged(
        RootNoteDetectionState state)
    {
        RootNoteStatusChanged?.Invoke(state);

        ChannelSettingsUI.Instance?.UpdateRootNoteVisual(this);
    }

    private void HandleRootNoteDetected(int detectedNote)
    {
        _trackSettings.detectedRootNote = detectedNote;
        SetRootNote(detectedNote);
    }

    public void SetupFromExistingClip(AudioClip clip, string sampleName)
    {
        if (clip == null) return;

        _sampleLoader?.CancelLoading();
        _pitchDetectionController?.Cancel();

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
        _sampleLoader?.CancelLoading();
        _pitchDetectionController?.Cancel();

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
