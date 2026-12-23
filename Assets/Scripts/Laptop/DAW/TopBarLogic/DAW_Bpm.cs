using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class DAW_Bpm : MonoBehaviour, IPointerDownHandler, IDragHandler, IScrollHandler
{
    [SerializeField] private float _lowerLimitBpm = 10f;
    [SerializeField] private float _upperLimitBpm = 500f;
    [SerializeField] private float _currentBpm = 90f;
    [SerializeField] private TextMeshProUGUI _bpmText;
    [SerializeField] private float _dragSensitivity = 0.5f;

    public static float CurrentBpm { get; private set; } = 90f;
    public static event Action<float> OnBpmChanged;

    private void Start()
    {
        SetBpm(_currentBpm);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        {
            float delta = eventData.delta.y * _dragSensitivity;
            SetBpm(_currentBpm + delta);
        }
    }

    public void OnScroll(PointerEventData eventData)
    {
        float step = eventData.scrollDelta.y > 0 ? 1f : -1f;
        SetBpm(_currentBpm + step);
    }

    public void SetBpm(float newBpm)
    {
        if (float.IsNaN(newBpm) || float.IsInfinity(newBpm)) return;
        float minBpm = float.IsFinite(_lowerLimitBpm) ? Mathf.Clamp(_lowerLimitBpm, 1f, 2000f) : 1f;
        float maxBpm = float.IsFinite(_upperLimitBpm) ? Mathf.Clamp(_upperLimitBpm, minBpm, 2000f) : 500f;
        maxBpm = Mathf.Max(minBpm, maxBpm);
        _currentBpm = Mathf.Clamp(newBpm, minBpm, maxBpm);
        CurrentBpm = _currentBpm;
        if (_bpmText != null)
        {
            _bpmText.text = _currentBpm.ToString("0.0");
        }
        OnBpmChanged?.Invoke(_currentBpm);
    }
}
