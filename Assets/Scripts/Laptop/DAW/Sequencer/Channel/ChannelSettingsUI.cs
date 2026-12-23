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
    private GameObject _samplePage;
    [SerializeField] private SampleEnvelopeSceneUI _sceneEnvelope;
    private TMP_Text _pageTitle;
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

        CreateSamplePages();
        gameObject.SetActive(false);
    }

    private void CreateSamplePages()
    {
        if (_waveformUI == null) return;
        RectTransform wave = (RectTransform)_waveformUI.transform;
        CreatePageButton(wave, "SMP", new Vector2(48f, 20f), new Vector2(-54f, 4f),
            new Vector2(1f, 0f), () => ShowSamplePage("SAMPLE"));
        CreatePageButton(wave, "ENV", new Vector2(48f, 20f), new Vector2(-4f, 4f),
            new Vector2(1f, 0f), () => ShowSamplePage("ENVELOPE"));

        _samplePage = new GameObject("Sample Pages", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform page = (RectTransform)_samplePage.transform;
        page.SetParent(transform, false);
        page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
        page.offsetMin = page.offsetMax = Vector2.zero;
        _samplePage.GetComponent<Image>().color = new Color(0.065f, 0.075f, 0.08f, 1f);
        CreatePageButton(page, "<", new Vector2(28f, 24f), new Vector2(5f, -5f),
            new Vector2(0f, 1f), ReturnToChannel);
        CreatePageButton(page, "X", new Vector2(28f, 24f), new Vector2(-5f, -5f),
            new Vector2(1f, 1f), Close);
        GameObject title = new GameObject("Page Title", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        RectTransform titleRect = (RectTransform)title.transform;
        titleRect.SetParent(page, false);
        titleRect.anchorMin = new Vector2(0f, 1f); titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(-80f, 30f);
        titleRect.anchoredPosition = new Vector2(0f, -4f);
        _pageTitle = title.GetComponent<TMP_Text>();
        if (_sampleNameText != null) _pageTitle.font = _sampleNameText.font;
        _pageTitle.fontSize = 18f;
        _pageTitle.alignment = TextAlignmentOptions.MidlineLeft;
        _pageTitle.color = new Color(0.3f, 0.95f, 0.15f);
        _pageTitle.raycastTarget = false;
        _samplePage.SetActive(false);

    }

    private void CreatePageButton(RectTransform parent, string caption, Vector2 size,
        Vector2 position, Vector2 anchor, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject(caption, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image), typeof(Button));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        obj.GetComponent<Image>().color = new Color(0.12f, 0.15f, 0.15f, 1f);
        obj.GetComponent<Button>().onClick.AddListener(action);
        string hint = caption switch
        {
            "SMP" => "Открыть страницу семпла",
            "ENV" => "Открыть редактор огибающих",
            "<" => "Вернуться к настройкам канала",
            _ => "Закрыть настройки канала"
        };
        obj.AddComponent<UIHintTrigger>().SetText(hint);
        GameObject label = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        RectTransform textRect = (RectTransform)label.transform;
        textRect.SetParent(rect, false);
        textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        TMP_Text text = label.GetComponent<TMP_Text>();
        if (_sampleNameText != null) text.font = _sampleNameText.font;
        text.text = caption;
        text.fontSize = 14f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.3f, 0.95f, 0.15f);
        text.raycastTarget = false;
    }

    private void ShowSamplePage(string page)
    {
        if (page == "ENVELOPE")
        {
            if (_sceneEnvelope == null || _currentTrack == null) return;
            _sceneEnvelope.Open(_currentTrack, ReturnToChannel, HandleMixerChannelChanged);
            _sceneEnvelope.transform.SetAsLastSibling();
            return;
        }
        if (_samplePage == null) return;
        _pageTitle.text = page + "  |  " + (_currentTrack != null ? _currentTrack.CurrentSampleName : "");
        _samplePage.SetActive(true);
        _samplePage.transform.SetAsLastSibling();
    }

    private void ReturnToChannel()
    {
        if (_samplePage != null) _samplePage.SetActive(false);
        if (_sceneEnvelope != null) _sceneEnvelope.gameObject.SetActive(false);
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

        ReturnToChannel();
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
        ReturnToChannel();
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
        if (_currentTrack == null) return;

        _currentTrack.SetMixerChannel(newChannel);
        _mixerChannelScroller?.SetChannelNumber(newChannel, notify: false);
        _sceneEnvelope?.SetMixerChannelNumber(newChannel);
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
