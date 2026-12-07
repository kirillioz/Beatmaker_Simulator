using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIWindow : MonoBehaviour
{
    [SerializeField] private RectTransform _windowRect;
    [SerializeField] private TextMeshProUGUI _maximizeButtonText;

    [Header("настройки таск-бара")]
    [SerializeField] private string _windowTitle = "";
    [SerializeField] private Sprite _windowIcon;

    [Header("Оконный режим")]
    [SerializeField] private Vector2 _windowedSize = new Vector2(720, 500);

    public string WindowTitle => _windowTitle;
    public Sprite WindowIcon => _windowIcon;

    [SerializeField] private Button _closeBtn;
    [SerializeField] private Button _minimizeBtn;
    [SerializeField] private Button _maximizeBtn;

    private Vector2 _savedPosition;
    private Vector2 _savedSize;
    private Vector2 _savedAnchorMin;
    private Vector2 _savedAnchorMax;
    private Vector2 _savedPivot;

    private bool _isMaximized = true;

    // public event System.Action OnWindowClosed;
    public event System.Action OnWindowMinimized;

    public static event System.Action<UIWindow> OnAnyWindowOpened;
    public static event System.Action<UIWindow> OnAnyWindowClosed;

    private void Awake()
    {
        if (_windowRect == null)
        {
            _windowRect = GetComponent<RectTransform>();
        }
    }

    private void OnEnable()
    {
        _closeBtn.onClick.AddListener(Close);
        _minimizeBtn.onClick.AddListener(Minimize);
        _maximizeBtn.onClick.AddListener(ToggleMaximized);

        OnAnyWindowOpened?.Invoke(this);
    }

    private void OnDisable()
    {
        _closeBtn.onClick.RemoveListener(Close);
        _minimizeBtn.onClick.RemoveListener(Minimize);
        _maximizeBtn.onClick.RemoveListener(ToggleMaximized);
    }

    public void Close()
    {

        /* 
         в дальнейшем добавить логику для игрока,
         если изменения делаешь то прежде чем закрыть надо спросить сохранить ли изменения?
        */
        gameObject.SetActive(false); 
        // OnWindowClosed?.Invoke();
        OnAnyWindowClosed?.Invoke(this);
    }

    public void Minimize()
    {
        gameObject.SetActive(false);
        OnWindowMinimized?.Invoke();
    }

    public void ToggleMaximized()
    {
        if (_isMaximized)
        {
            _windowRect.anchorMin = new Vector2(0.5f, 0.5f);
            _windowRect.anchorMax = new Vector2(0.5f, 0.5f);

            _windowRect.sizeDelta = _windowedSize;

            _windowRect.anchoredPosition = new Vector2(0, 20);

            _isMaximized = false;
        }
        else
        {
            _windowRect.anchorMin = Vector2.zero;
            _windowRect.anchorMax = Vector2.one;

            _windowRect.offsetMin = new Vector2(0, 40);
            _windowRect.offsetMax = Vector2.zero;

            _isMaximized = true;
        }
    }
    public void ToggleMinimizeFromTaskbar()
    {
        if (gameObject.activeSelf)
        {
            Minimize();
        }
        else
        {
            gameObject.SetActive(true);
            // Магия Windows: вытаскиваем окно на передний план поверх всех остальных!
            transform.SetAsLastSibling();
        }
    }
}
