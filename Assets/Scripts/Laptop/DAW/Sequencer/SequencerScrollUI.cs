
using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Отвечает за пагинацию сетки каналов (по 16 шагов),
/// состояние нижнего ScrollbarRow и корректный Page Clamping при уменьшении шагов.
/// </summary>
public class SequencerScrollUI : MonoBehaviour
{
    [Header("Components")]
    [Tooltip("Контейнер строки скроллбара, который скрывается, если шагов <= 16")]
    [SerializeField] private GameObject _scrollbarRow;
    [SerializeField] private Scrollbar _scrollbar;

    [Header("Managers")]
    [SerializeField] private PatternManager _manager;

    private const int STEPS_PER_PAGE = 16;
    private int _currentSteps = 16;
    private float _currentScroll = 0f;

    /// <summary>
    /// Транслирует нормализованную позицию скролла [0..1]
    /// для StepRulerUI, сетки каналов и курсора.
    /// </summary>
    public static event Action<float> OnStepScrolled;

    private void Awake()
    {
        if (_manager == null)
            _manager = GetComponentInParent<PatternManager>();

        if (_scrollbar == null)
            _scrollbar = GetComponentInChildren<Scrollbar>(true);
    }

    private void Start()
    {
        if (_manager != null)
        {
            PatternData pattern = _manager.CurrentPattern;

            if (pattern != null)
                HandleStepCountChanged(pattern.StepCount);
        }
        else
        {
            HandleStepCountChanged(_currentSteps);
        }
    }

    private void OnEnable()
    {
        if (_manager != null)
        {
            _manager.OnStepCountChanged += HandleStepCountChanged;
            _manager.OnPatternSelected += HandlePatternChanged;
        }

        if (_scrollbar != null)
            _scrollbar.onValueChanged.AddListener(OnScrollbarValueChanged);
    }

    private void OnDisable()
    {
        if (_manager != null)
        {
            _manager.OnStepCountChanged -= HandleStepCountChanged;
            _manager.OnPatternSelected -= HandlePatternChanged;
        }

        if (_scrollbar != null)
            _scrollbar.onValueChanged.RemoveListener(OnScrollbarValueChanged);
    }

    private void HandlePatternChanged(PatternData pattern)
    {
        if (pattern == null) return;

        HandleStepCountChanged(pattern.StepCount);
    }

    /// <summary>
    /// Алгоритм пагинации и Page Clamping при изменении количества шагов.
    /// </summary>
    private void HandleStepCountChanged(int newSteps)
    {
        // 1. Вычисляем текущую страницу до изменения.
        int oldTotalPages = Mathf.Max(
            1,
            Mathf.CeilToInt(_currentSteps / (float)STEPS_PER_PAGE)
        );

        int currentPage = oldTotalPages > 1
            ? Mathf.RoundToInt(_currentScroll * (oldTotalPages - 1))
            : 0;

        _currentSteps = newSteps;

        // 2. Если шагов 16 или меньше — скрываем скроллбар.
        if (_currentSteps <= STEPS_PER_PAGE)
        {
            if (_scrollbarRow != null)
                _scrollbarRow.SetActive(false);

            ApplyScrollPosition(0f, 1f);
            return;
        }

        // 3. Шагов больше 16 — активируем строку скроллбара.
        if (_scrollbarRow != null)
            _scrollbarRow.SetActive(true);

        int newTotalPages = Mathf.CeilToInt(
            _currentSteps / (float)STEPS_PER_PAGE
        );

        int clampedPage = Mathf.Clamp(
            currentPage,
            0,
            newTotalPages - 1
        );

        float targetScroll = (float)clampedPage / (newTotalPages - 1);
        float pageSize = 1f / newTotalPages;

        ApplyScrollPosition(targetScroll, pageSize);
    }

    private void ApplyScrollPosition(float scrollValue, float handleSize)
    {
        _currentScroll = scrollValue;

        if (_scrollbar != null)
        {
            _scrollbar.size = handleSize;

            // Предотвращаем лишний двойной вызов OnScrollbarValueChanged.
            _scrollbar.SetValueWithoutNotify(scrollValue);
        }

        OnStepScrolled?.Invoke(scrollValue);
    }

    private void OnScrollbarValueChanged(float value)
    {
        _currentScroll = value;
        OnStepScrolled?.Invoke(value);
    }
}
