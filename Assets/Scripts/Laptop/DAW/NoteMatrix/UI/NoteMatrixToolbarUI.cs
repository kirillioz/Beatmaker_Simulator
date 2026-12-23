using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class NoteMatrixToolbarUI : MonoBehaviour
{
    public NoteMatrixTool CurrentTool { get; private set; } = NoteMatrixTool.Draw;

    public event Action<NoteMatrixTool> OnToolChanged;

    [SerializeField] private Button _btnDraw;
    [SerializeField] private Button _btnDelete;
    [SerializeField] private Image _imageDraw;
    [SerializeField] private Image _imageDelete;
    [SerializeField] private TextMeshProUGUI _textDraw;
    [SerializeField] private TextMeshProUGUI _textDelete;

    [SerializeField] private SnapMenuUI _snapMenu;
    [SerializeField] private Button _btnSnapMenu;
    [SerializeField] private TextMeshProUGUI _textSnap;
    public GridSnapMode CurrentSnap { get; private set; } = GridSnapMode.Sixteenth;
    public event Action<GridSnapMode> OnSnapChanged;

    [Header("Кнопка и меню Scale")]
    [SerializeField] private Button _btnScale;
    [SerializeField] private TextMeshProUGUI _textScale;
    [SerializeField] private ScaleMenuUI _scaleMenu;
    public event Action<MidiRootNote, MusicalScale> OnScaleChanged;

    [Header("Цвета надписей")]
    [SerializeField] private Color _textActiveColor;
    [SerializeField] private Color _textInactiveColor;
    [Header("Кнопка Clear")]
    [SerializeField] private Button _btnClear;

    [Header("Длина паттерна")]
    [SerializeField] private PatternManager _patternManager;
    [SerializeField] private Button _btnStepDec;
    [SerializeField] private Button _btnStepInc;
    [SerializeField] private TMP_Text _textStepCount;

    public event Action OnClearClicked;
    public event Action OnGhostChanged;
    public bool GhostEnabled { get; private set; }
    public MidiRootNote CurrentRoot { get; private set; }
    public MusicalScale CurrentScale { get; private set; }
    [SerializeField] private Button _btnGhost;
    [SerializeField] private TMP_Text _textGhost;

    private void Awake()
    {
        if (_textGhost == null && _btnGhost != null)
            _textGhost = _btnGhost.GetComponentInChildren<TMP_Text>(true);
        if (_textGhost != null) _textGhost.color = GhostEnabled ? _textActiveColor : _textInactiveColor;
        if (_btnStepDec != null) _btnStepDec.onClick.AddListener(DecreaseSteps);
        if (_btnStepInc != null) _btnStepInc.onClick.AddListener(IncreaseSteps);
        if (_btnGhost != null) _btnGhost.onClick.AddListener(ToggleGhost);
        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnStepCountChanged += UpdateStepCount;
            PatternManager.Instance.OnPatternSelected += HandlePatternSelected;
            HandlePatternSelected(PatternManager.Instance.CurrentPattern);
        }
        _btnDraw.onClick.AddListener(HandleDrawClicked);
        _btnDelete.onClick.AddListener(HandleDeleteClicked);
        _btnClear.onClick.AddListener(HandleClearClicked);
        _btnSnapMenu.onClick.AddListener(HandleSnapModeCLicked);

        _snapMenu.OnSnapSelected += HandleSnapSelected;

        _btnScale.onClick.AddListener(HandleScaleButtonClicked);
        _scaleMenu.OnScaleSelected += HandleScaleSelected;

        SelectTool(NoteMatrixTool.Draw);
        UpdateScaleText(MusicalScale.Off);
    }

    private void OnEnable()
    {
        if (PatternManager.Instance == null) return;
        PatternManager.Instance.OnStepCountChanged -= UpdateStepCount;
        PatternManager.Instance.OnPatternSelected -= HandlePatternSelected;
        PatternManager.Instance.OnStepCountChanged += UpdateStepCount;
        PatternManager.Instance.OnPatternSelected += HandlePatternSelected;
        HandlePatternSelected(PatternManager.Instance.CurrentPattern);
    }

    private void OnDestroy()
    {
        if (_btnStepDec != null) _btnStepDec.onClick.RemoveListener(DecreaseSteps);
        if (_btnStepInc != null) _btnStepInc.onClick.RemoveListener(IncreaseSteps);
        if (_btnGhost != null) _btnGhost.onClick.RemoveListener(ToggleGhost);
        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnStepCountChanged -= UpdateStepCount;
            PatternManager.Instance.OnPatternSelected -= HandlePatternSelected;
        }
        _btnDraw.onClick.RemoveListener(HandleDrawClicked);
        _btnDelete.onClick.RemoveListener(HandleDeleteClicked);
        _btnClear.onClick.RemoveListener(HandleClearClicked);

        _snapMenu.OnSnapSelected -= HandleSnapSelected;

        _btnSnapMenu.onClick.RemoveListener(HandleSnapModeCLicked);

        _btnScale.onClick.RemoveListener(HandleScaleButtonClicked);
        _scaleMenu.OnScaleSelected -= HandleScaleSelected;
    }

    private int StepChangeAmount()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) ? 1 : 4;
    }

    private void DecreaseSteps() => PatternManager.Instance?.ChangeCurrentPatternStepCount(-StepChangeAmount());
    private void IncreaseSteps() => PatternManager.Instance?.ChangeCurrentPatternStepCount(StepChangeAmount());
    private void HandlePatternSelected(PatternData pattern)
    {
        if (pattern != null) UpdateStepCount(pattern.StepCount);
    }
    private void UpdateStepCount(int count)
    {
        if (_textStepCount != null) _textStepCount.text = count.ToString();
    }
    private void ToggleGhost()
    {
        GhostEnabled = !GhostEnabled;
        if (_textGhost != null) _textGhost.color = GhostEnabled ? _textActiveColor : _textInactiveColor;
        OnGhostChanged?.Invoke();
    }

    public void SelectTool(NoteMatrixTool tool)
    {
        CurrentTool = tool;

        bool isDraw = (tool == NoteMatrixTool.Draw);

        _textDraw.color = isDraw ? _textActiveColor : _textInactiveColor;

        _textDelete.color = isDraw ? _textInactiveColor : _textActiveColor;

        OnToolChanged?.Invoke(CurrentTool);
    }

    private void HandleDrawClicked()
    {
        SelectTool(NoteMatrixTool.Draw);
    }

    private void HandleDeleteClicked()
    {
        SelectTool(NoteMatrixTool.Delete);
    }

    private void HandleClearClicked()
    {
        OnClearClicked?.Invoke();
    }

    private void HandleSnapModeCLicked()
    {
        _snapMenu.Toggle();
    }

    private void HandleSnapSelected(GridSnapMode mode)
    {
        CurrentSnap = mode;
        UpdateSnapText(mode);

        _textSnap.color = (mode != GridSnapMode.None) ? _textActiveColor : _textInactiveColor;

        OnSnapChanged?.Invoke(CurrentSnap);

    }

    private void UpdateSnapText(GridSnapMode mode)
    {
        switch (mode)
        {
            case GridSnapMode.None: _textSnap.text = "SNAP: NONE"; break;
            case GridSnapMode.Bar: _textSnap.text = "SNAP: 1/1"; break;
            case GridSnapMode.Quarter: _textSnap.text = "SNAP: 1/4"; break;
            case GridSnapMode.Eighth: _textSnap.text = "SNAP: 1/8"; break;
            case GridSnapMode.Sixteenth: _textSnap.text = "SNAP: 1/16"; break;
            case GridSnapMode.Triplet: _textSnap.text = "SNAP: 1/3T"; break;
            case GridSnapMode.Sextuplet: _textSnap.text = "SNAP: 1/6T"; break;
        }
    }

    private void HandleScaleButtonClicked()
    {
        _scaleMenu.Toggle(); // Вот теперь по клику меню будет открываться и закрываться!
    }

    private void HandleScaleSelected(MidiRootNote root, MusicalScale scale)
    {
        CurrentRoot = root;
        CurrentScale = scale;
        UpdateScaleText(scale);
        OnScaleChanged?.Invoke(root, scale);
    }

    private void UpdateScaleText(MusicalScale scale)
    {
        _textScale.text = "SCALE";
        _textScale.color = (scale != MusicalScale.Off) ? _textActiveColor : _textInactiveColor;
    }
}
