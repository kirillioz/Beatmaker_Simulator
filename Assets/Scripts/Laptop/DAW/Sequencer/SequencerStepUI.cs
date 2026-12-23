using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SequencerStepUI : MonoBehaviour
{
    private int _index;
    private bool _isActive = false;
    private bool _available = true;
    public event Action<int, bool> onStepToggled;   

    private Image _ledImage;
    private Button _button;
    private Color _defaultColor;
    [SerializeField] private Color _flashColor = Color.white;
    private Coroutine _flashCoroutine;


    private void Awake()
    {
        InitializeVisuals();
    }

    private void InitializeVisuals()
    {
        if (_button != null) return;
        _button = GetComponent<Button>();
        _defaultColor = _button.image.color;
        Transform ledTransform = transform.Find("LED");
        if (ledTransform != null)
        {
            _ledImage = ledTransform.GetComponent<Image>();
        }
        else
        {
            Debug.LogError($"[SequencerStepUI] Не найден дочерний объект LED у {gameObject.name}!");
        }

        if (_ledImage != null)
        {
            _ledImage.enabled = false;
        }

        // _steps = GetComponentInChildren<SequencerStepUI>(true);
    }

    private void Reset()
    {
    }

    private void OnEnable()
    {
        _button.onClick.AddListener(OnButtonClick);
        
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(OnButtonClick);
        if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
        _flashCoroutine = null;
        UpdateVisuals();
    }

    private void OnButtonClick()
    {
        _isActive = !_isActive;
        UpdateVisuals();
        onStepToggled?.Invoke(_index, _isActive);

        // ВРЕМЕННЫЙ ДЕБАГ:
        // Debug.Log($"[КЛИК] Шаг {_index} переключен! Состояние: {_isActive}. Светодиод enabled: {_ledImage.enabled}");
    }

    private void UpdateVisuals()
    {
        // 1. Включаем/выключаем зеленый светодиод
        if (_ledImage != null)
            _ledImage.enabled = _isActive;

        // 2. Меняем цвет кнопки: если активен — делаем светлее (белый плюс дефолтный)
        if (_button.image != null)
        {
            _button.image.color = GetIdleColor();
        }
    }

    public void SetState(bool isActive)
    {
        InitializeVisuals();
        _isActive = isActive;
        UpdateVisuals();
    }

    public void Initialize(int index)
    {
        InitializeVisuals();
        _index = index;
    }

    public void SetAvailable(bool isAvailable)
    {
        InitializeVisuals();
        _available = isAvailable;
        _button.interactable = isAvailable;
        _button.image.color = isAvailable
            ? _defaultColor
            : new Color(_defaultColor.r * 0.25f, _defaultColor.g * 0.25f, _defaultColor.b * 0.25f, 0.35f);

        if (!isAvailable)
        {
            if (_ledImage != null) _ledImage.enabled = false;
        }
        else UpdateVisuals();
    }

    public void Flash()
    {
        if (!_isActive || !isActiveAndEnabled || !gameObject.activeInHierarchy) return;
        if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
        _flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        Color targetIdleColor = GetIdleColor();
        _button.image.color = _flashColor;
        float elapsed = 0f, duration = 0.1f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            _button.image.color = Color.Lerp(_flashColor, targetIdleColor, elapsed / duration);
            yield return null;
        }

        _button.image.color = targetIdleColor;
        _flashCoroutine = null;
    }

    private Color GetIdleColor()
    {
        if (!_available)
            return new Color(_defaultColor.r * 0.25f, _defaultColor.g * 0.25f, _defaultColor.b * 0.25f, 0.35f);
        return _isActive ? Color.Lerp(_defaultColor, Color.white, 0.5f) : _defaultColor;
    }
}
