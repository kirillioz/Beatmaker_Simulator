using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TrackKnob : MonoBehaviour, IPointerClickHandler, IDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Диапазон значений")]
    [SerializeField] private float _currentValue;
    [SerializeField] private float _minValue = 0f;
    [SerializeField] private float _maxValue = 1f;
    [SerializeField] private float _defaultValue = 0.8f;
    [SerializeField] private float _sensitivity = 0.005f;

    [Header("Визуал")]
    [SerializeField] private RectTransform _indicatorRect;
    [SerializeField] private Image _arcFillImage;
    [SerializeField] private float _minAngle = 135f;
    [SerializeField] private float _maxAngle = -135f;

    [Header("Подсказка")]
    [SerializeField] private string _knobTitle = "VOL";
    [SerializeField] private KnobDisplayType _displayType = KnobDisplayType.Percent;

    public enum KnobDisplayType { Percent, Pan, Raw }

    public event Action<float> OnValueChanged;

    private int _lastHintValue = -999999;

    public float Value => _currentValue;

    public void SetValue(float newValue, bool notify = true)
    {
        _currentValue = Mathf.Clamp(newValue, _minValue, _maxValue);
        UpdateVisuals();

        if (notify)
        {
            OnValueChanged?.Invoke(_currentValue);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        bool isShift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
        float currentSensitivity = isShift ? (_sensitivity * 0.25f) : _sensitivity;

        float delta = eventData.delta.y * currentSensitivity;
        SetValue(_currentValue + delta, notify: true);

        UpdateHintThrottled();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (eventData.clickCount == 2)
        {
            SetValue(_defaultValue, notify: true);
            UpdateHintThrottled(force: true);
        }
    }

    private void UpdateVisuals()
    {
        float t = Mathf.InverseLerp(_minValue, _maxValue, _currentValue);

        if (_indicatorRect != null)
        {
            float angle = Mathf.Lerp(_minAngle, _maxAngle, t);
            _indicatorRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        if (_arcFillImage != null)
        {
            _arcFillImage.fillAmount = t;
        }
    }

    private void UpdateHintThrottled(bool force = false)
    {
        int currentInt = Mathf.RoundToInt(_currentValue * 100f);
        if (force || currentInt != _lastHintValue)
        {
            _lastHintValue = currentInt;
            UIHintBus.ShowHint(GetFormattedHint());
        }
    }

    private string GetFormattedHint()
    {
        switch (_displayType)
        {
            case KnobDisplayType.Percent:
                return $"{_knobTitle}: {Mathf.RoundToInt(_currentValue * 100f)}%";

            case KnobDisplayType.Pan:
                int panVal = Mathf.RoundToInt(_currentValue * 100f);
                if (panVal == 0) return $"{_knobTitle}: Center";
                return panVal < 0 ? $"{_knobTitle}: {Mathf.Abs(panVal)}% Left" : $"{_knobTitle}: {panVal}% Right";

            default:
                return $"{_knobTitle}: {_currentValue:F2}";
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _lastHintValue = Mathf.RoundToInt(_currentValue * 100f);
        UIHintBus.ShowHint(GetFormattedHint());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        UIHintBus.ClearHint();
    }

    private void OnValidate()
    {
        UpdateVisuals();
    }
}