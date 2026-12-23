using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public abstract class BaseKnob : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler,
    IEndDragHandler, IPointerExitHandler, IPointerEnterHandler, IPointerDownHandler
{
    public enum KnobDisplayMode
    {
        Percent,
        PercentValue,
        Semitones,
        Pan,
        Raw
    }

    [Header("Настройки значений")]
    [SerializeField] private float _minValue;
    [SerializeField] private float _maxValue;
    [SerializeField] private float _defaultValue;

    [Header("Настройки вращений")]
    [SerializeField] private float _minAngle = 135f;
    [SerializeField] private float _maxAngle = -135f;
    [SerializeField] private float _dragSensitivity = 0.005f;

    [Header("Дискретный режим")]
    [SerializeField] private bool _isDiscrete = false;
    [SerializeField] private float _stepSize = 1f;

    [Header("Настройки подсказки")]
    [SerializeField] private string _knobTitle = "KNOB";
    [SerializeField] private KnobDisplayMode _displayMode = KnobDisplayMode.Percent;

    [SerializeField] private RectTransform _pointerRect;

    private float _currentValue;
    private float _dragAccumulator;
    private int _lastHintValue;
    private bool _hovered;
    private bool _dragging;
    private bool _hasBeenInitialized;

    public event Action<float> OnValueChanged;

    public float CurrentValue => _currentValue;

    private void Start()
    {
        if (!_hasBeenInitialized)
        {
            SetValue(_defaultValue, notify: false);
        }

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

        bool isShiftMode = Keyboard.current != null &&
            (Keyboard.current.shiftKey.isPressed);

        float sensitivity = isShiftMode ? _dragSensitivity * 0.25f : _dragSensitivity;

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

        if (eventData.clickCount == 2)
        {
            SetValue(_defaultValue);
            _dragAccumulator = _currentValue;
            UpdateHint(force: true);
        }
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

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        _dragAccumulator = _currentValue;
    }

    private void UpdateVisuals()
    {
        if (_pointerRect == null) return;

        float t = Mathf.InverseLerp(_minValue, _maxValue, _currentValue);

        float angle = Mathf.Lerp(_minAngle, _maxAngle, t);

        _pointerRect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    public void SetValue(float newValue, bool notify = true)
    {
        if (_isDiscrete && _stepSize > 0f)
        {
            newValue = _minValue +
                Mathf.Round((newValue - _minValue) / _stepSize) * _stepSize;
        }

        float clampedValue = Mathf.Clamp(newValue, _minValue, _maxValue);

        bool hasChanged = !Mathf.Approximately(_currentValue, clampedValue);

        _currentValue = clampedValue;
        _hasBeenInitialized = true;

        UpdateVisuals();

        if (hasChanged && notify)
            OnValueChanged?.Invoke(_currentValue);
    }
    public void SetValueWithoutNotify(float newValue)
    {
        SetValue(newValue, notify: false);
    }

    private string GetFormattedHint()
    {
        switch (_displayMode)
        {
            case KnobDisplayMode.Percent:
                int percent = Mathf.RoundToInt(_currentValue * 100f);
                return $"{_knobTitle}: {percent}%";

            case KnobDisplayMode.PercentValue:
                int percentValue = Mathf.RoundToInt(_currentValue);
                return $"{_knobTitle}: {percentValue}%";

            case KnobDisplayMode.Semitones:
                int semitones = Mathf.RoundToInt(_currentValue);

                if (semitones > 0)
                    return $"{_knobTitle}: +{semitones} st";

                return $"{_knobTitle}: {semitones} st";

            case KnobDisplayMode.Pan:
                int panValue = Mathf.RoundToInt(Mathf.Abs(_currentValue) * 100f);

                if (panValue == 0)
                    return $"{_knobTitle}: Center";

                return _currentValue < 0
                    ? $"{_knobTitle}: {panValue}% Left"
                    : $"{_knobTitle}: {panValue}% Right";

            default:
                return $"{_knobTitle}: {_currentValue:F2}";
        }
    }

    private void UpdateHint(bool force = false)
    {
        if (!_hovered && !_dragging) return;
        int precision = _displayMode == KnobDisplayMode.PercentValue ||
                        _displayMode == KnobDisplayMode.Semitones ? 1 : 100;
        int displayValue = Mathf.RoundToInt(_currentValue * precision);
        if (!force && displayValue == _lastHintValue) return;
        _lastHintValue = displayValue;
        string text = GetFormattedHint();
        if (_hovered) UIHintBus.ShowHint(this, text);
        if (_dragging) UIHintBus.ShowDragHint(this, text);
    }
}
