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
    [SerializeField] private SwingKnob _swingKnob;

    // Временное событие для совместимости со старой системой.
    // public static event Action<int> OnStepCountChanged;

    private void Awake()
    {
        if (_manager == null)
            _manager = GetComponentInParent<PatternManager>();
    }

    private void Start()
    {
        if (_manager != null)
            UpdateHeaderUI(_manager.CurrentPattern);
    }

    private void OnEnable()
    {
        if (_manager != null)
        {
            _manager.OnPatternSelected += UpdateHeaderUI;
            _manager.OnStepCountChanged += HandleStepCountChanged;
        }

        _patternButton?.onClick.AddListener(OnPatternButtonClicked);
        _btnStepDec?.onClick.AddListener(OnDecClicked);
        _btnStepInc?.onClick.AddListener(OnIncClicked);

        if (_swingKnob != null)
            _swingKnob.OnValueChanged += HandleSwingChanged;
    }

    private void OnDisable()
    {
        if (_manager != null)
        {
            _manager.OnPatternSelected -= UpdateHeaderUI;
            _manager.OnStepCountChanged -= HandleStepCountChanged;
        }

        _patternButton?.onClick.RemoveListener(OnPatternButtonClicked);
        _btnStepDec?.onClick.RemoveListener(OnDecClicked);
        _btnStepInc?.onClick.RemoveListener(OnIncClicked);

        if (_swingKnob != null)
            _swingKnob.OnValueChanged -= HandleSwingChanged;
    }

    private void OnPatternButtonClicked() => _menu?.ToggleMenu();

    private void OnDecClicked() => ChangeSteps(-1);

    private void OnIncClicked() => ChangeSteps(1);

    public void UpdateHeaderUI(PatternData patternData)
    {
        if (patternData == null) return;

        if (_patternButtonText != null)
            _patternButtonText.text = $"[SEQ:{patternData.Name}]";

        UpdateStepText(patternData.StepCount);

        if (_swingKnob != null)
            _swingKnob.SetValueWithoutNotify(patternData.SwingPercent);
    }

    private void ChangeSteps(int direction)
    {
        if (_manager == null || _manager.CurrentPattern == null)
            return;

        bool isShift = Keyboard.current != null &&
                       Keyboard.current.shiftKey.isPressed;

        int delta = isShift ? 1 : 4;

        _manager.ChangeCurrentPatternStepCount(direction * delta);
    }

    private void HandleStepCountChanged(int stepCount)
    {
        UpdateStepText(stepCount);
    }

    private void UpdateStepText(int stepCount)
    {
        if (_stepCountText != null)
            _stepCountText.text = stepCount.ToString();
    }

    private void HandleSwingChanged(float value)
    {
        if (_manager == null) return;

        PatternData currentPattern = _manager.CurrentPattern;

        if (currentPattern == null) return;

        currentPattern.SetSwingPercent(Mathf.RoundToInt(value));
    }
}
