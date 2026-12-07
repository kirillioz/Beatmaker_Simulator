using UnityEngine;
using UnityEngine.UI;

public class TaskBarItemUI : MonoBehaviour
{
    [SerializeField] private Image _iconImage;
    [SerializeField] private Button _button;

    private UIWindow _linkedWindow;

    public void Initialize(UIWindow window)
    {
        _linkedWindow = window;

        if (_iconImage != null && window.WindowIcon != null)
        {
            _iconImage.sprite = window.WindowIcon;
        }

        _button.onClick.AddListener(OnItemClicked);
    }

    private void OnItemClicked()
    {
        if (_linkedWindow != null)
        {
            _linkedWindow.ToggleMinimizeFromTaskbar();
        }
    }

    private void OnDestroy()
    {
        _button.onClick.RemoveListener(OnItemClicked);
    }
}
