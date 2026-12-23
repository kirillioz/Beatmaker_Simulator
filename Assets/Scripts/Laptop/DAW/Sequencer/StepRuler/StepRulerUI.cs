
using System;
using UnityEngine;

/// <summary>
/// Управляет линейкой шагов секвенсора: пул ячеек, масштабирование под количество тактов
/// и трансляция запросов на перемотку.
/// </summary>
public class StepRulerUI : MonoBehaviour
{
    [Header("UI Hierarchy")]
    [SerializeField] private RectTransform _rulerStrip;
    [SerializeField] private StepRulerCellUI _stepRulerPrefab;
    [SerializeField] private RectTransform _viewport;

    private const int CELL_LIMIT = 64;
    private StepRulerCellUI[] _cells = new StepRulerCellUI[CELL_LIMIT];
    private float _currentScroll = 0f;

    public static event Action<int> OnStepSeekRequested;
    public static event Action OnRulerUpdated;

    public static void RequestSeek(int stepIndex) => OnStepSeekRequested?.Invoke(stepIndex);

    private void Awake()
    {
        for (int i = 0; i < CELL_LIMIT; i++)
        {
            StepRulerCellUI cell = Instantiate(_stepRulerPrefab, _rulerStrip);
            cell.Setup(i, HandleCellClicked);
            _cells[i] = cell;
        }
    }

    private void Start()
    {
        if (PatternManager.Instance != null)
        {
            UpdateSteps(PatternManager.Instance.CurrentPattern);
        }
    }

    private void OnEnable()
    {
        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnPatternSelected += UpdateSteps;
            PatternManager.Instance.OnStepCountChanged += HandleStepCountChanged;
        }

        SequencerScrollUI.OnStepScrolled += HandleStepScrolled;
    }

    private void OnDisable()
    {
        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnPatternSelected -= UpdateSteps;
            PatternManager.Instance.OnStepCountChanged -= HandleStepCountChanged;
        }

        SequencerScrollUI.OnStepScrolled -= HandleStepScrolled;
    }

    private void HandleCellClicked(int stepIndex)
    {
        OnStepSeekRequested?.Invoke(stepIndex);
    }

    private void HandleStepScrolled(float normalizedScroll)
    {
        _currentScroll = normalizedScroll;

        if (_rulerStrip == null || _viewport == null) return;

        float maxOffset = Mathf.Max(
            0f,
            _rulerStrip.sizeDelta.x - _viewport.rect.width
        );

        _rulerStrip.anchoredPosition = new Vector2(
            -normalizedScroll * maxOffset,
            _rulerStrip.anchoredPosition.y
        );
    }

    public void UpdateSteps(PatternData pattern)
    {
        if (pattern == null || _rulerStrip == null || _viewport == null)
            return;

        if (_viewport.rect.width <= 0)
            Canvas.ForceUpdateCanvases();

        int totalBars = Mathf.Max(
            1,
            Mathf.CeilToInt(pattern.StepCount / 16f)
        );

        int totalVisibleSteps = totalBars * 16;

        _rulerStrip.sizeDelta = new Vector2(
            _viewport.rect.width * totalBars,
            _rulerStrip.sizeDelta.y
        );

        for (int i = 0; i < _cells.Length; i++)
        {
            _cells[i].gameObject.SetActive(i < totalVisibleSteps);
        }

        _currentScroll = 0f;
        HandleStepScrolled(0f);

        OnRulerUpdated?.Invoke();
    }

    private void HandleStepCountChanged(int count)
    {
        UpdateSteps(PatternManager.Instance?.CurrentPattern);
    }
}
