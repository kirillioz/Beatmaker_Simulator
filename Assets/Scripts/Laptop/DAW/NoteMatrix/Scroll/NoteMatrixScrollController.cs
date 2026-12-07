using UnityEngine;

public class NoteMatrixScrollController : BaseScrollController
{
    [SerializeField] private RectTransform _pianoContent;
    [SerializeField] private RectTransform _gridContent;
    [SerializeField] private RectTransform _visibleViewport;

    protected override void ExecuteScroll(float scrollAmount)
    {
        if (_pianoContent == null || _visibleViewport == null) return;

        // 1. Узнаем текущую позицию Y
        float currentY = _pianoContent.anchoredPosition.y;

        // 2. Считаем новый Y (scrollAmount уже посчитан базовым классом с учетом Ctrl)
        float targetY = currentY - scrollAmount;

        // 3. Вычисляем минимальную границу
        float minY = -(_pianoContent.rect.height - _visibleViewport.rect.height);

        // 4. Ограничиваем значение через Clamp
        targetY = Mathf.Clamp(targetY, minY, 0f);

        // 5. Двигаем клавиши пианино
        _pianoContent.anchoredPosition = new Vector2(_pianoContent.anchoredPosition.x, targetY);

        // 6. Синхронно двигаем сетку нот (если она назначена)
        if (_gridContent != null)
        {
            _gridContent.anchoredPosition = new Vector2(_gridContent.anchoredPosition.x, targetY);
        }
    }
}