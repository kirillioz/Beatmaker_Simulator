using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Универсальный круговой UI-регулятор для окон настроек (громкость, питч, фильтры).
/// Поддерживает непрерывный и дискретный режимы (по шагам/полутонам), сброс по Double-Click
/// и тонкую подстройку с зажатым Shift.
/// </summary>
public class UIKnob : MonoBehaviour,
    IPointerDownHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IPointerClickHandler,
    IPointerEnterHandler,
    IPointerExitHandler
{
    public enum KnobDisplayMode
    {
        Percent,    // для START, LEN, OUT (0% .. 100%)
        Semitones,  // для PITCH (-12 st .. +12 st)
        Raw         // чистое число
    }

    [Header("Настройки диапазона")]
    [SerializeField] private float _minValue = -1f;
    [SerializeField] private float _maxValue = 1f;
    [SerializeField] private float _defaultValue = 0f;
    [SerializeField] private float _minAngle = 135f;
    [SerializeField] private float _maxAngle = -135f;
    [SerializeField] private float _dragSensitivity = 0.005f;
    [SerializeField] private RectTransform _pointerRect;

    [Header("Дискретный режим (для питча/нот)")]
    [SerializeField] private bool _isDiscrete = false;
    [SerializeField] private float _stepSize = 1f;

    [Header("Подсказки (UIHintBus)")]
    [SerializeField] private string _knobTitle = "KNOB";
    [SerializeField] private KnobDisplayMode _displayMode = KnobDisplayMode.Percent;

    private float _dragAccumulator;
    private bool _hovered;
    private bool _dragging;
    private int _lastHintValue;
    private float _currentValue = float.MinValue;

    public float CurrentValue => _currentValue;
    public event Action<float> OnValueChanged;

    private void Start()
    {
        _dragAccumulator = _defaultValue;
        SetValue(_defaultValue);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        _dragAccumulator = _currentValue;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        _dragging = true;
        UpdateHint(force: true);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        EndDrag();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        // Если зажат Shift — уменьшаем чувствительность в 4 раза для точной настройки
        bool isPrecisionMode = Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        float sensitivity = isPrecisionMode ? (_dragSensitivity * 0.25f) : _dragSensitivity;

        float range = _maxValue - _minValue;
        float delta = eventData.delta.y * sensitivity * range;

        _dragAccumulator += delta;
        _dragAccumulator = Mathf.Clamp(_dragAccumulator, _minValue, _maxValue);

        SetValue(_dragAccumulator);
        UpdateHint();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        // Двойной клик сбрасывает крутилку в значение по умолчанию
        if (eventData.clickCount == 2)
        {
            _dragAccumulator = _defaultValue;
            SetValue(_defaultValue);
        }

        UpdateHint(force: true);
    }

    public void SetValue(float newValue, bool notify = true)
    {
        if (_isDiscrete)
        {
            newValue = Mathf.Round(newValue / _stepSize) * _stepSize;
        }

        float clampedValue = Mathf.Clamp(newValue, _minValue, _maxValue);

        // Защита от лишних перерисовок и холостых событий
        if (Mathf.Approximately(_currentValue, clampedValue)) return;

        _currentValue = clampedValue;
        _dragAccumulator = clampedValue;

        // Вращение стрелки/указателя
        if (_pointerRect != null)
        {
            float t = Mathf.InverseLerp(_minValue, _maxValue, _currentValue);
            float angle = Mathf.Lerp(_minAngle, _maxAngle, t);
            _pointerRect.localEulerAngles = new Vector3(0, 0, angle);
        }

        if (notify)
            OnValueChanged?.Invoke(_currentValue);
    }

    public void SetValueWithoutNotify(float newValue)
    {
        SetValue(newValue, notify: false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _hovered = true;
        UpdateHint(force: true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ClearHover();
    }

    private void OnDisable()
    {
        ClearHover();
        EndDrag();
    }

    private void EndDrag()
    {
        _dragging = false;
        UIHintBus.EndDragHint(this);
    }

    private void ClearHover()
    {
        _hovered = false;
        UIHintBus.ClearHint(this);
    }

    private void UpdateHint(bool force = false)
    {
        if (!_hovered && !_dragging) return;
        int precision = _displayMode == KnobDisplayMode.Semitones ? 1 : 100;
        int displayValue = Mathf.RoundToInt(_currentValue * precision);
        if (!force && displayValue == _lastHintValue) return;
        _lastHintValue = displayValue;
        string text = GetFormattedHint();
        if (_hovered) UIHintBus.ShowHint(this, text);
        if (_dragging) UIHintBus.ShowDragHint(this, text);
    }

    private string GetFormattedHint()
    {
        switch (_displayMode)
        {
            case KnobDisplayMode.Semitones:
                int semi = Mathf.RoundToInt(_currentValue);
                if (semi > 0) return $"{_knobTitle}: +{semi} st";
                if (semi < 0) return $"{_knobTitle}: {semi} st";
                return $"{_knobTitle}: 0 st";

            case KnobDisplayMode.Percent:
                int percent = Mathf.RoundToInt(_currentValue * 100f);
                return $"{_knobTitle}: {percent}%";

            default:
                return $"{_knobTitle}: {_currentValue:F2}";
        }
    }
}
