using UnityEngine;
using UnityEngine.UI;

public class TrackContextMenuUI : MonoBehaviour, ICloseable
{
    [SerializeField] private RectTransform _menuPanel;
    [SerializeField] private Button _clearButton;
    [SerializeField] private Button _deleteButton;
    [SerializeField] private Button _cloneButton;
    [SerializeField] private UIBackdrop _backdrop;

    [Header("Умное позиционирование")]
    [Tooltip("Отступ от нижнего края экрана (высота нижней статус-панели с часами и Ready)")]
    [SerializeField] private float _bottomPadding = 65f;

    private bool _isOpen = false;
    private TrackRow _currentTargetTrack;

    public static TrackContextMenuUI Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        _clearButton.onClick.AddListener(HandleClearClick);
        _deleteButton.onClick.AddListener(HandleDeleteClick);
        _cloneButton.onClick.AddListener(HandleCloneClick);
    }

    private void OnDisable()
    {
        _clearButton.onClick.RemoveListener(HandleClearClick);
        _deleteButton.onClick.RemoveListener(HandleDeleteClick);
        _cloneButton.onClick.RemoveListener(HandleCloneClick);

        UnsubscribeFromCurrentTarget();
    }

    public void Open(TrackRow targetTrack, RectTransform anchor)
    {
        if (targetTrack == null || anchor == null || _menuPanel == null)
            return;

        UnsubscribeFromCurrentTarget();

        _currentTargetTrack = targetTrack;
        _currentTargetTrack.RootNoteStatusChanged += HandleRootNoteStatusChanged;

        UpdateCloneButtonInteractable(targetTrack.RootNoteStatus);

        gameObject.SetActive(true);
        _isOpen = true;

        // Принудительно пересчитываем размеры меню, чтобы знать его точную высоту.
        LayoutRebuilder.ForceRebuildLayoutImmediate(_menuPanel);

        // Умное позиционирование (вверх или вниз).
        PositionMenu(anchor);

        if (_backdrop != null)
            _backdrop.Show(this);
    }

    private void PositionMenu(RectTransform anchor)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? (canvas.worldCamera != null ? canvas.worldCamera : Camera.main)
            : null;

        RectTransform parentRect = _menuPanel.parent as RectTransform;
        if (parentRect == null)
        {
            _menuPanel.position = anchor.position;
            return;
        }

        // Получаем углы кнопки:
        // [0] - левый нижний, [1] - левый верхний, [2] - правый верхний, [3] - правый нижний.
        Vector3[] anchorCorners = new Vector3[4];
        anchor.GetWorldCorners(anchorCorners);

        // Переводим нижний край кнопки в локальные координаты родителя меню.
        Vector2 screenBottom = RectTransformUtility.WorldToScreenPoint(cam, anchorCorners[0]);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenBottom, cam, out Vector2 localBottom);

        float menuHeight = _menuPanel.rect.height;

        // Проверяем: влезает ли меню вниз, не перекрывая нижний статус-бар.
        bool fitsBelow = (localBottom.y - menuHeight) >= (parentRect.rect.yMin + _bottomPadding);

        if (fitsBelow)
        {
            // Открываем ВНИЗ: верх меню цепляется к низу кнопки.
            _menuPanel.pivot = new Vector2(0f, 1f);
            _menuPanel.position = anchorCorners[0];
        }
        else
        {
            // Открываем ВВЕРХ: низ меню цепляется к верху кнопки.
            _menuPanel.pivot = new Vector2(0f, 0f);
            _menuPanel.position = anchorCorners[1];
        }
    }

    public void Close()
    {
        UnsubscribeFromCurrentTarget();

        _isOpen = false;
        _currentTargetTrack = null;
        gameObject.SetActive(false);

        if (_backdrop != null)
            _backdrop.Hide();
    }

    private void HandleClearClick()
    {
        if (_currentTargetTrack != null)
            _currentTargetTrack.ClearSteps();

        Close();
    }

    private void HandleDeleteClick()
    {
        if (_currentTargetTrack != null)
            TrackManager.Instance?.DeleteTrack(_currentTargetTrack);

        Close();
    }

    private void HandleCloneClick()
    {
        if (_currentTargetTrack != null &&
            _currentTargetTrack.RootNoteStatus != RootNoteDetectionState.Detecting)
        {
            TrackManager.Instance?.CloneTrack(_currentTargetTrack);
        }

        Close();
    }

    private void HandleRootNoteStatusChanged(RootNoteDetectionState state)
    {
        UpdateCloneButtonInteractable(state);
    }

    private void UpdateCloneButtonInteractable(RootNoteDetectionState state)
    {
        if (_cloneButton != null)
            _cloneButton.interactable = state != RootNoteDetectionState.Detecting;
    }

    private void UnsubscribeFromCurrentTarget()
    {
        if (_currentTargetTrack != null)
        {
            _currentTargetTrack.RootNoteStatusChanged -= HandleRootNoteStatusChanged;
        }
    }
}
