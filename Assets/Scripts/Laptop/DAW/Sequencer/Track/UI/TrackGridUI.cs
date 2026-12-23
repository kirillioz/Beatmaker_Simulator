using System;
using UnityEngine;
using UnityEngine.UI;

public class TrackGridUI : MonoBehaviour
{
    [SerializeField] private RectTransform _viewport;
    private RectTransform _gridRect;
    private SequencerStepUI[] _steps;
    private NotePreviewGraphic _notePreview;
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

        GameObject preview = new GameObject("Note Preview", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(LayoutElement));
        RectTransform rect = (RectTransform)preview.transform;
        rect.SetParent(_gridRect, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        preview.GetComponent<LayoutElement>().ignoreLayout = true;
        _notePreview = preview.AddComponent<NotePreviewGraphic>();
        // The preview is visible only in matrix mode, when step buttons are hidden.
        _notePreview.raycastTarget = true;
        preview.AddComponent<UIHintTrigger>().SetText("Миниатюра нот этой дорожки");
        _notePreview.color = new Color(0.55f, 0.9f, 0.5f, 1f);
        preview.SetActive(false);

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
        if (_steps != null && stepIndex >= 0 && stepIndex < _steps.Length &&
            _steps[stepIndex].isActiveAndEnabled)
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

        PatternTrackData track = pattern.GetTrack(trackIndex);
        bool showNotes = track != null && track.IsMatrixMode;
        if (_notePreview != null)
        {
            _notePreview.SetTrack(showNotes ? track : null, stepCount);
            _notePreview.gameObject.SetActive(showNotes);
        }

        for (int i = 0; i < _steps.Length; i++)
        {
            bool isVisible = !showNotes && i < totalVisibleSteps;
            _steps[i].gameObject.SetActive(isVisible);

            bool isAvailable = i < stepCount;
            _steps[i].SetAvailable(isAvailable);

            _steps[i].SetState(isAvailable && pattern.GetStep(trackIndex, i));
        }
    }
}
