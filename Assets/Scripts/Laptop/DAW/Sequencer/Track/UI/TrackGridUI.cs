using System;
using UnityEngine;

public class TrackGridUI : MonoBehaviour
{
    [SerializeField] private RectTransform _viewport;
    private RectTransform _gridRect;
    private SequencerStepUI[] _steps;
    private const int STEPS_PER_BAR = 16;

    // Глобально запоминает текущий скролл для всех дорожек в студии:
    private static float _globalNormalizedScroll = 0f;
    private float _currentNormalizedScroll = 0f;

    public event Action<int, bool> OnStepToggled;

    private void Awake()
    {
        _gridRect = GetComponent<RectTransform>();
        _steps = GetComponentsInChildren<SequencerStepUI>(true);

        for (int i = 0; i < _steps.Length; i++)
        {
            _steps[i].Initialize(i);
            _steps[i].onStepToggled += HandleChildStepToggled;
        }

        _currentNormalizedScroll = _globalNormalizedScroll;
    }

    private void OnDestroy()
    {
        if (_steps != null)
        {
            for (int i = 0; i < _steps.Length; i++)
            {
                if (_steps[i] != null)
                    _steps[i].onStepToggled -= HandleChildStepToggled;
            }
        }
    }

    private void HandleChildStepToggled(int stepIndex, bool state)
    {
        OnStepToggled?.Invoke(stepIndex, state);
    }

    public void FlashStep(int stepIndex)
    {
        if (stepIndex >= 0 && stepIndex < _steps.Length)
        {
            _steps[stepIndex].Flash();
        }
    }

    public void SetScrollOffset(float normalizedScroll)
    {
        _globalNormalizedScroll = Mathf.Clamp01(normalizedScroll);
        _currentNormalizedScroll = _globalNormalizedScroll;
        ApplyScrollOffset();
    }

    private void ApplyScrollOffset()
    {
        if (_viewport == null || _gridRect == null) return;

        float maxOffset = Mathf.Max(0f, _gridRect.sizeDelta.x - _viewport.rect.width);
        _gridRect.anchoredPosition = new Vector2(-_currentNormalizedScroll * maxOffset, _gridRect.anchoredPosition.y);
    }

    public void UpdateGrid(int stepCount, PatternData pattern, int trackIndex)
    {
        if (_viewport == null || pattern == null || _gridRect == null) return;

        if (_viewport.rect.width <= 0)
        {
            Canvas.ForceUpdateCanvases();
        }

        int totalBars = Mathf.Max(1, Mathf.CeilToInt((float)stepCount / STEPS_PER_BAR));
        int totalVisibleSteps = totalBars * STEPS_PER_BAR;

        _gridRect.sizeDelta = new Vector2(_viewport.rect.width * totalBars, _gridRect.sizeDelta.y);

        // Всегда подтягиваем актуальный скролл при обновлении
        _currentNormalizedScroll = _globalNormalizedScroll;
        ApplyScrollOffset();

        for (int i = 0; i < _steps.Length; i++)
        {
            bool isVisible = i < totalVisibleSteps;
            _steps[i].gameObject.SetActive(isVisible);

            bool isAvailable = i < stepCount;
            _steps[i].SetAvailable(isAvailable);

            if (isVisible && isAvailable)
            {
                _steps[i].SetState(pattern.GetStep(trackIndex, i));
            }
        }
    }
}