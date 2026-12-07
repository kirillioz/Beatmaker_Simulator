using UnityEngine;

public class BrowserScrollController : BaseScrollController
{
    [SerializeField] private RectTransform _browserContent;
    [SerializeField] private RectTransform _browserViewport;

    protected override void ExecuteScroll(float scrollAmount)
    {
        if (_browserContent == null || _browserViewport == null) return;

        // 1. Берем текущую позицию контента браузера
        float currentY = _browserContent.anchoredPosition.y;

        // 2. Считаем новый Y (в обычных вертикальных списках со скроллом направление может отличаться, 
        // поэтому здесь может быть как плюс, так и минус в зависимости от твоего UI)
        float targetY = currentY - scrollAmount;

        // 3. Вычисляем границы, чтобы контент не улетал в бесконечность
        float maxHeight = Mathf.Max(0f, _browserContent.rect.height - _browserViewport.rect.height);

        // 4. Ограничиваем от 0 до максимальной высоты списка
        targetY = Mathf.Clamp(targetY, 0f, maxHeight);

        // 5. Применяем позицию
        _browserContent.anchoredPosition = new Vector2(_browserContent.anchoredPosition.x, targetY);
    }
}