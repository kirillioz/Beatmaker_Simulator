using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Отображает бегущую полосу воспроизведения (Playhead) поверх сетки секвенсора.
/// Синхронизируется с тиками аудио-метронома (DAWMetronome).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class StepRulerPlayheadCursor : MonoBehaviour
{
    [Header("Grid Reference")]
    [Tooltip("Контейнер ячеек линейки (RulerStrip)")]
    [SerializeField] private RectTransform _rulerGrid;

    [Header("Colors")]
    [SerializeField] private Color _patternCursorColor = new Color(1f, 0.55f, 0f);
    [SerializeField] private Color _songCursorColor = new Color(0f, 1f, 0.3f);

    private RectTransform _rect;
    private Image _cursorImage;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _cursorImage = GetComponent<Image>();

        if (_cursorImage != null)
        {
            _cursorImage.color = _patternCursorColor;
        }
    }

    private void OnEnable()
    {
        DAWMetronome.OnStepTick += MoveToStep;
        DAWTransportModeToggle.OnModeChanged += UpdateColor;
        StepRulerUI.OnRulerUpdated += ResetToStart;

        UpdateColor(DAWTransportModeToggle.CurrentMode);
    }

    private void OnDisable()
    {
        DAWMetronome.OnStepTick -= MoveToStep;
        DAWTransportModeToggle.OnModeChanged -= UpdateColor;
        StepRulerUI.OnRulerUpdated -= ResetToStart;
    }

    /// <summary>
    /// Перемещает курсор точно к указанному шагу.
    /// </summary>
    public void MoveToStep(int stepIndex)
    {
        if (_rulerGrid == null || stepIndex < 0 || stepIndex >= _rulerGrid.childCount)
            return;

        if (_rulerGrid.GetChild(stepIndex) is RectTransform cell)
        {
            float leftEdgeOffset = cell.rect.width * cell.pivot.x;
            _rect.anchoredPosition = new Vector2(
                _rulerGrid.anchoredPosition.x + cell.anchoredPosition.x - leftEdgeOffset,
                _rect.anchoredPosition.y
            );
        }
    }

    public void ResetToStart()
    {
        MoveToStep(0);
    }

    private void UpdateColor(DAWMode dawMode)
    {
        if (_cursorImage == null) return;
        _cursorImage.color = (dawMode == DAWMode.Pattern) ? _patternCursorColor : _songCursorColor;
    }
}