using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System;

public class NoteMatrixScrollController : BaseScrollController
{
    public event Action<float> OnHorizontalScrolled;
    public event Action<float> OnZoomRequested;
    private float _horizontalOffset;
    public float HorizontalOffset => _horizontalOffset;
    [SerializeField] private RectTransform _pianoContent;
    [SerializeField] private RectTransform _gridContent;
    [SerializeField] private RectTransform _visibleViewport;
    private Scrollbar _horizontalBar;
    private Scrollbar _verticalBar;

    private void Start()
    {
        RefreshScrollbars();
    }

    public void RefreshScrollbars()
    {
        if (_gridContent == null || _gridContent.parent is not RectTransform viewport ||
            _pianoContent == null || _visibleViewport == null)
            return;
        if (_horizontalBar == null)
        {
            _horizontalBar = CreateBar(viewport, false);
            _verticalBar = CreateBar(viewport, true);
            _horizontalBar.onValueChanged.AddListener(SetHorizontalNormalized);
            _verticalBar.onValueChanged.AddListener(SetVerticalNormalized);
        }

        float maxX = Mathf.Max(0f, _gridContent.rect.width - viewport.rect.width);
        float maxY = Mathf.Max(0f, _pianoContent.rect.height - _visibleViewport.rect.height);
        _horizontalBar.size = Mathf.Clamp01(viewport.rect.width / Mathf.Max(1f, _gridContent.rect.width));
        _verticalBar.size = Mathf.Clamp01(_visibleViewport.rect.height / Mathf.Max(1f, _pianoContent.rect.height));
        _horizontalBar.SetValueWithoutNotify(maxX > 0f ? _horizontalOffset / maxX : 0f);
        _verticalBar.SetValueWithoutNotify(maxY > 0f ? -_pianoContent.anchoredPosition.y / maxY : 0f);
        _horizontalBar.gameObject.SetActive(maxX > 0.01f);
        _verticalBar.gameObject.SetActive(maxY > 0.01f);
        _horizontalBar.transform.SetAsLastSibling();
        _verticalBar.transform.SetAsLastSibling();
    }

    private static Scrollbar CreateBar(RectTransform parent, bool vertical)
    {
        GameObject root = new GameObject(vertical ? "Matrix Vertical Scrollbar" : "Matrix Horizontal Scrollbar",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
        RectTransform rect = (RectTransform)root.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = vertical ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        if (vertical)
        {
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(10f, -10f);
            rect.anchoredPosition = new Vector2(0f, 10f);
        }
        else
        {
            rect.sizeDelta = new Vector2(-10f, 10f);
        }
        root.GetComponent<Image>().color = new Color(0.09f, 0.11f, 0.11f, 1f);
        root.AddComponent<UIHintTrigger>().SetText(vertical ? "Прокрутить звуковысотные ряды" : "Прокрутить время");
        GameObject slide = new GameObject("Sliding Area", typeof(RectTransform));
        RectTransform area = (RectTransform)slide.transform;
        area.SetParent(rect, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(1f, 1f);
        area.offsetMax = new Vector2(-1f, -1f);
        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform handleRect = (RectTransform)handle.transform;
        handleRect.SetParent(area, false);
        handleRect.sizeDelta = Vector2.zero;
        Image image = handle.GetComponent<Image>();
        image.color = new Color(0.24f, 0.65f, 0.22f, 1f);
        Scrollbar bar = root.GetComponent<Scrollbar>();
        bar.direction = vertical ? Scrollbar.Direction.BottomToTop : Scrollbar.Direction.LeftToRight;
        bar.handleRect = handleRect;
        bar.targetGraphic = image;
        return bar;
    }

    private void SetHorizontalNormalized(float value)
    {
        if (_gridContent == null || _gridContent.parent is not RectTransform viewport) return;
        SetHorizontalOffset(value * Mathf.Max(0f, _gridContent.rect.width - viewport.rect.width));
    }

    private void SetVerticalNormalized(float value)
    {
        if (_pianoContent == null || _visibleViewport == null) return;
        float targetY = -value * Mathf.Max(0f, _pianoContent.rect.height - _visibleViewport.rect.height);
        _pianoContent.anchoredPosition = new Vector2(_pianoContent.anchoredPosition.x, targetY);
        if (_gridContent != null)
            _gridContent.anchoredPosition = new Vector2(_gridContent.anchoredPosition.x, targetY);
    }

    public override void OnScroll(PointerEventData eventData)
    {
        bool shift = Keyboard.current != null &&
            (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        bool ctrl = Keyboard.current != null &&
            (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed);
        float horizontal = eventData.scrollDelta.x;
        if (shift && !Mathf.Approximately(eventData.scrollDelta.y, 0f))
        {
            OnZoomRequested?.Invoke(eventData.scrollDelta.y > 0f ? 1.25f : 0.8f);
            return;
        }
        if (!shift && !ctrl && Mathf.Approximately(horizontal, 0f))
        {
            base.OnScroll(eventData);
            return;
        }

        if (_gridContent == null || _gridContent.parent is not RectTransform viewport) return;
        float maxOffset = Mathf.Max(0f, _gridContent.rect.width - viewport.rect.width);
        float delta = !Mathf.Approximately(horizontal, 0f) ? horizontal : -eventData.scrollDelta.y;
        if (Mathf.Approximately(delta, 0f)) return;
        _horizontalOffset = Mathf.Clamp(_horizontalOffset + Mathf.Sign(delta) * _baseStep * 3f, 0f, maxOffset);
        ApplyHorizontalOffset();
    }

    public void ResetHorizontal()
    {
        _horizontalOffset = 0f;
        ApplyHorizontalOffset();
    }

    public void SetHorizontalOffset(float offset)
    {
        if (_gridContent == null || _gridContent.parent is not RectTransform viewport) return;
        _horizontalOffset = Mathf.Clamp(offset, 0f, Mathf.Max(0f, _gridContent.rect.width - viewport.rect.width));
        ApplyHorizontalOffset();
    }

    private void ApplyHorizontalOffset()
    {
        if (_gridContent != null)
            _gridContent.anchoredPosition = new Vector2(-_horizontalOffset, _gridContent.anchoredPosition.y);
        OnHorizontalScrolled?.Invoke(_horizontalOffset);
        RefreshScrollbars();
    }

    protected override void ExecuteScroll(float scrollAmount)
    {
        if (_pianoContent == null || _visibleViewport == null) return;

        // 1. Узнаем текущую позицию Y
        float currentY = _pianoContent.anchoredPosition.y;

        // 2. Считаем новый Y (scrollAmount уже посчитан базовым классом с учетом Ctrl)
        float targetY = currentY - scrollAmount;

        // 3. Вычисляем минимальную границу
        float minY = Mathf.Min(0f, -(_pianoContent.rect.height - _visibleViewport.rect.height));

        // 4. Ограничиваем значение через Clamp
        targetY = Mathf.Clamp(targetY, minY, 0f);

        // 5. Двигаем клавиши пианино
        _pianoContent.anchoredPosition = new Vector2(_pianoContent.anchoredPosition.x, targetY);

        // 6. Синхронно двигаем сетку нот (если она назначена)
        if (_gridContent != null)
        {
            _gridContent.anchoredPosition = new Vector2(_gridContent.anchoredPosition.x, targetY);
        }
        RefreshScrollbars();
    }
}
