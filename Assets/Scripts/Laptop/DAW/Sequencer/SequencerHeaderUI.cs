using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// Отвечает исключительно за UI шапки секвенсора:
/// отображение имени паттерна, вызов меню и счетчик шагов.
/// </summary>
public class SequencerHeaderUI : MonoBehaviour
{
    [Header("Managers & Popups")]
    [SerializeField] private PatternManager _manager;
    [SerializeField] private PatternMenuUI _menu;

    [Header("Pattern Selector UI")]
    [SerializeField] private Button _patternButton;
    [SerializeField] private TMP_Text _patternButtonText;

    [Header("Steps Counter UI")]
    [SerializeField] private Button _btnStepDec;
    [SerializeField] private Button _btnStepInc;
    [SerializeField] private TMP_Text _stepCountText;
    [Header("Swing UI")]
    [SerializeField] private Button _btnSwingDec;
    [SerializeField] private Button _btnSwingInc;
    [SerializeField] private TMP_Text _swingValueText;

    [Header("Settings")]
    [SerializeField] private int _currentSteps = 16;
    private const int MIN_STEPS = 4;
    private const int MAX_STEPS = 64;

    // Событие для внешних систем (ScrollUI, Grid, AudioEngine)
    public static event Action<int> OnStepCountChanged;

    private void Awake()
    {
        if (_manager == null)
            _manager = GetComponentInParent<PatternManager>();
    }

    private void Start()
    {
        if (_manager != null)
            UpdateHeaderUI(_manager.CurrentPattern);

        UpdateStepText();
    }

    private void OnEnable()
    {
        if (_manager != null)
            _manager.OnPatternSelected += UpdateHeaderUI;

        _patternButton?.onClick.AddListener(OnPatternButtonClicked);
        _btnStepDec?.onClick.AddListener(OnDecClicked);
        _btnStepInc?.onClick.AddListener(OnIncClicked);

        _btnSwingDec?.onClick.AddListener(OnSwingDecClicked);
        _btnSwingInc?.onClick.AddListener(OnSwingIncClicked);
    }

    private void OnDisable()
    {
        if (_manager != null)
            _manager.OnPatternSelected -= UpdateHeaderUI;

        _patternButton?.onClick.RemoveListener(OnPatternButtonClicked);
        _btnStepDec?.onClick.RemoveListener(OnDecClicked);
        _btnStepInc?.onClick.RemoveListener(OnIncClicked);

        _btnSwingDec?.onClick.RemoveListener(OnSwingDecClicked);
        _btnSwingInc?.onClick.RemoveListener(OnSwingIncClicked);
    }

    private void OnPatternButtonClicked() => _menu?.ToggleMenu();
    private void OnDecClicked() => ChangeSteps(-1);
    private void OnIncClicked() => ChangeSteps(1);
    private void OnSwingDecClicked() => ChangeSwing(-1);
    private void OnSwingIncClicked() => ChangeSwing(1);

    public void UpdateHeaderUI(PatternData patternData)
    {
        if (patternData == null) return;

        if (_patternButtonText != null)
            _patternButtonText.text = $"[SEQ:{patternData.Name}]";

        _currentSteps = patternData.StepCount;
        UpdateStepText();

        UpdateSwingText(patternData.SwingPercent);
    }

    private void ChangeSteps(int direction)
    {
        bool isShift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
        int delta = isShift ? 1 : 4;

        _currentSteps = Mathf.Clamp(_currentSteps + direction * delta, MIN_STEPS, MAX_STEPS);
        UpdateStepText();

        _manager.CurrentPattern?.SetStepCount(_currentSteps);
        OnStepCountChanged?.Invoke(_currentSteps);
    }

    private void UpdateStepText()
    {
        if (_stepCountText != null)
            _stepCountText.text = _currentSteps.ToString();
    }

    private void ChangeSwing(int direction)
    {
        PatternData currentPattern = _manager.CurrentPattern;

        if (currentPattern == null) return;

        int newSwing = currentPattern.SwingPercent + direction;

        currentPattern.SetSwingPercent(newSwing);

        UpdateSwingText(currentPattern.SwingPercent);
    }

    private void UpdateSwingText(int value)
    {
        if (_swingValueText != null)
            _swingValueText.text = value.ToString();
    }
}