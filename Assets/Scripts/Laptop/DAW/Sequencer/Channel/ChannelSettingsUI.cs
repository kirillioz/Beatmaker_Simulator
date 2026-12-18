using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Модальное окно детальных настроек выбранного канала (Channel Settings / Sampler).
/// Позволяет регулировать питч дорожки и отображает имя загруженного сэмпла.
/// Интегрировано с системой UIBackdrop (ICloseable).
/// </summary>
public class ChannelSettingsUI : MonoBehaviour, ICloseable
{
    [Header("Модальное управление")]
    [SerializeField] private Button _btnExit;
    [SerializeField] private UIBackdrop _backdrop;

    [Header("[REV / NORM]")]
    [SerializeField] private Button _btnReverse;
    [SerializeField] private Button _btnNormal;
    [SerializeField] private GameObject _activeReverseSprite;
    [SerializeField] private GameObject _activeNormalSprite;

    [Header("UI Элементы")]
    [SerializeField] private TextMeshProUGUI _sampleNameText;
    [SerializeField] private UINumberScroller _mixerChannelScroller;
    [SerializeField] private UINoteScroller _rootNoteScroller;
    [SerializeField] private SamplePitchKnob _pitchKnob;
    [SerializeField] private SampleStartKnob _startKnob;
    [SerializeField] private SampleLengthKnob _lenKnob;
    [SerializeField] private SampleOutKnob _outKnob;
    [SerializeField] private ChannelWaveformUI _waveformUI;
    [SerializeField] private Button _btnNoteMatrix;
    [SerializeField] private NoteMatrixUI _noteMatrixUI;

    private TrackRow _currentTrack;
    private static ChannelSettingsUI _instance;

    public TrackRow CurrentTrack => _currentTrack;

    public static ChannelSettingsUI Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<ChannelSettingsUI>(
                    FindObjectsInactive.Include
                );
            }

            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance == null)
            _instance = this;

        if (_btnExit != null)
            _btnExit.onClick.AddListener(Close);

        gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (_waveformUI != null)
            _waveformUI.OnWaveformClicked += HandleWaveformClicked;

        if (_btnNormal != null)
            _btnNormal.onClick.AddListener(HandleNormalClicked);

        if (_btnReverse != null)
            _btnReverse.onClick.AddListener(HandleReverseClicked);

        if (_btnNoteMatrix != null)
            _btnNoteMatrix.onClick.AddListener(HandleNoteMatrixClicked);
    }

    private void OnDisable()
    {
        if (_waveformUI != null)
            _waveformUI.OnWaveformClicked -= HandleWaveformClicked;

        if (_btnNormal != null)
            _btnNormal.onClick.RemoveListener(HandleNormalClicked);

        if (_btnReverse != null)
            _btnReverse.onClick.RemoveListener(HandleReverseClicked);

        if (_btnNoteMatrix != null)
            _btnNoteMatrix.onClick.RemoveListener(HandleNoteMatrixClicked);
    }

    private void OnDestroy()
    {
        if (_btnExit != null)
            _btnExit.onClick.RemoveListener(Close);

        if (_instance == this)
            _instance = null;
    }

    public void UpdateVolumeVisual(float volume)
    {
        if (_outKnob != null)
            _outKnob.SetValueWithoutNotify(volume);
    }

    public void ToggleForTrack(TrackRow track)
    {
        if (gameObject.activeSelf && _currentTrack == track)
            Close();
        else
            Open(track);
    }

    public void Open(TrackRow track)
    {
        if (track == null)
            return;

        UnsubscribeAllKnobs();

        if (_backdrop != null)
            _backdrop.Show(this);

        _currentTrack = track;

        UpdateSampleNameVisual(_currentTrack);
        UpdateReverseVisuals(_currentTrack.Settings.isReversed);

        if (_mixerChannelScroller != null)
        {
            _mixerChannelScroller.SetChannelNumber(
                _currentTrack.Settings.mixerChannel,
                notify: false
            );

            _mixerChannelScroller.OnChannelSwitched += HandleMixerChannelChanged;
        }

        if (_rootNoteScroller != null)
        {
            _rootNoteScroller.OnRootNoteChanged += HandleRootNoteChanged;
            UpdateRootNoteVisual(_currentTrack);
        }

        if (_pitchKnob != null)
        {
            _pitchKnob.SetValue(_currentTrack.Settings.pitch);
            _pitchKnob.OnValueChanged += HandlePitchChanged;
        }

        if (_startKnob != null)
        {
            _startKnob.SetValue(_currentTrack.Settings.start);
            _startKnob.OnValueChanged += HandleStartChanged;
        }

        if (_lenKnob != null)
        {
            _lenKnob.SetValue(_currentTrack.Settings.length);
            _lenKnob.OnValueChanged += HandleLengthChanged;
        }

        if (_outKnob != null)
        {
            _outKnob.SetValue(_currentTrack.Settings.outVolume);
            _outKnob.OnValueChanged += HandleOutChanged;
        }

        gameObject.SetActive(true);

        if (_waveformUI != null)
        {
            _waveformUI.RenderWaveForm(
                _currentTrack.CurrentClip,
                _currentTrack.Settings.start,
                _currentTrack.Settings.length,
                _currentTrack.Settings.isReversed
            );
        }
    }

    public void Close()
    {
        if (_backdrop != null)
            _backdrop.Hide();

        UnsubscribeAllKnobs();

        if (_waveformUI != null)
            _waveformUI.Clear();

        _currentTrack = null;
        gameObject.SetActive(false);
    }

    public void UpdateSampleNameVisual(TrackRow track)
    {
        if (track == null ||
            _currentTrack != track ||
            _sampleNameText == null)
        {
            return;
        }

        string sampleName = track.CurrentSampleName;

        _sampleNameText.text = string.IsNullOrWhiteSpace(sampleName)
            ? "— No Sample —"
            : sampleName;
    }

    /// <summary>
    /// Обновляет Root Note согласно текущему состоянию анализа.
    /// Вызывается при открытии окна и при изменении состояния детектора.
    /// </summary>
    public void UpdateRootNoteVisual(TrackRow track)
    {
        if (track == null ||
            _currentTrack != track ||
            _rootNoteScroller == null)
        {
            return;
        }

        switch (track.RootNoteStatus)
        {
            case RootNoteDetectionState.Detecting:
                _rootNoteScroller.ShowStatus("ROOT: DETECTING...", true);
                break;

            case RootNoteDetectionState.NotFound:
                _rootNoteScroller.ShowStatus("ROOT: NOT FOUND", false);
                break;

            default:
                _rootNoteScroller.SetOriginalNote(
                    track.Settings.detectedRootNote
                );

                _rootNoteScroller.SetNote(
                    track.Settings.rootNote,
                    notify: false
                );
                break;
        }
    }

    private void UnsubscribeAllKnobs()
    {
        if (_pitchKnob != null)
            _pitchKnob.OnValueChanged -= HandlePitchChanged;

        if (_startKnob != null)
            _startKnob.OnValueChanged -= HandleStartChanged;

        if (_lenKnob != null)
            _lenKnob.OnValueChanged -= HandleLengthChanged;

        if (_outKnob != null)
            _outKnob.OnValueChanged -= HandleOutChanged;

        if (_mixerChannelScroller != null)
            _mixerChannelScroller.OnChannelSwitched -= HandleMixerChannelChanged;

        if (_rootNoteScroller != null)
            _rootNoteScroller.OnRootNoteChanged -= HandleRootNoteChanged;
    }

    private void HandleMixerChannelChanged(int newChannel)
    {
        if (_currentTrack != null)
            _currentTrack.SetMixerChannel(newChannel);
    }

    private void HandleReverseClicked()
    {
        if (_currentTrack == null)
            return;

        if (!_currentTrack.Settings.isReversed)
        {
            _currentTrack.SetReversed(true);
            UpdateReverseVisuals(true);
            UpdateWaveformVisuals();
        }
    }

    private void HandleNormalClicked()
    {
        if (_currentTrack == null)
            return;

        if (_currentTrack.Settings.isReversed)
        {
            _currentTrack.SetReversed(false);
            UpdateReverseVisuals(false);
            UpdateWaveformVisuals();
        }
    }

    private void UpdateReverseVisuals(bool isReversed)
    {
        if (_activeNormalSprite != null)
            _activeNormalSprite.SetActive(!isReversed);

        if (_activeReverseSprite != null)
            _activeReverseSprite.SetActive(isReversed);
    }

    private void HandlePitchChanged(float value)
    {
        if (_currentTrack != null)
            _currentTrack.SetPitch(value);
    }

    private void HandleOutChanged(float value)
    {
        if (_currentTrack != null)
            _currentTrack.SetVolume(value);
    }

    private void HandleStartChanged(float start)
    {
        if (_currentTrack == null)
            return;

        float validStart = Mathf.Min(start, _currentTrack.Settings.length);
        _currentTrack.SetStart(validStart);

        UpdateWaveformVisuals();
    }

    private void HandleLengthChanged(float length)
    {
        if (_currentTrack == null)
            return;

        float validLength = Mathf.Max(length, _currentTrack.Settings.start);
        _currentTrack.SetLength(validLength);

        UpdateWaveformVisuals();
    }

    private void HandleWaveformClicked()
    {
        _currentTrack?.PlayImmediate();
    }

    private void HandleRootNoteChanged(int newNote)
    {
        if (_currentTrack != null)
            _currentTrack.SetRootNote(newNote);
    }

    private void HandleNoteMatrixClicked()
    {
        if (_currentTrack == null || _noteMatrixUI == null)
            return;

        int trackIndex = _currentTrack.TrackIndex;
        int rootNote = _currentTrack.Settings.rootNote;
        Close();

        _noteMatrixUI.Open(trackIndex, rootNote);
    }

    private void UpdateWaveformVisuals()
    {
        if (_waveformUI == null || _currentTrack == null)
            return;

        _waveformUI.RenderWaveForm(
            _currentTrack.CurrentClip,
            _currentTrack.Settings.start,
            _currentTrack.Settings.length,
            _currentTrack.Settings.isReversed
        );
    }
}
