using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DAWClipLogic : MonoBehaviour
{
    [SerializeField] private bool _isClipEnabled;

    [SerializeField] private Button _clipButton;
    [SerializeField] private Image _bgImage;
    [SerializeField] private TextMeshProUGUI _textClip;
    [SerializeField] private Outline _outline;

    [Header("Палитра цветов кнопок")]
    [SerializeField] private Color _activeBgColor;
    [SerializeField] private Color _activeOutlineColor;
    [SerializeField] private Color _activeTextColor;
    [SerializeField] private Color _inactiveBgColor;
    [SerializeField] private Color _inactiveOutlineColor;
    [SerializeField] private Color _inactiveTextColor;

    public event System.Action<bool> OnClipToggled;

    private void Start()
    {
        _clipButton.onClick.AddListener(ToggleClip);
        UpdateVisuals();
    }

    public void ToggleClip()
    {
        _isClipEnabled = !_isClipEnabled;
        UpdateVisuals();
        OnClipToggled?.Invoke(_isClipEnabled);
        Debug.Log($"Режим клиппирования - состояние {_isClipEnabled}");
    }

    private void UpdateVisuals()
    {
        if (_bgImage != null) _bgImage.color = _isClipEnabled ? _activeBgColor : _inactiveBgColor;
        if (_textClip != null) _textClip.color = _isClipEnabled ? _activeTextColor : _inactiveTextColor;
        if (_outline != null) _outline.effectColor = _isClipEnabled ? _activeOutlineColor : _inactiveOutlineColor;
    }

    private void OnDestroy()
    {
        if (_clipButton != null) _clipButton.onClick.RemoveListener(ToggleClip);
    }
}
