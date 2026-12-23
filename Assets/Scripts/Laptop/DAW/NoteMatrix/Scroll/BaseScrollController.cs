using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem; // Подключаем пространство имен нового ввода

public abstract class BaseScrollController : MonoBehaviour, IScrollHandler
{
    [Header("Scroll Settings")]
    [SerializeField] protected float _baseStep = 18f;
    [SerializeField] private float _ctrlMultiplier = 4f; // Во сколько раз ускоряемся с зажатым Ctrl

    public virtual void OnScroll(PointerEventData eventData)
    {
        // 1. Получаем направление скролла (-1 или 1)
        float direction = Mathf.Sign(eventData.scrollDelta.y);

        // 2. Проверяем зажатый Ctrl через НОВЫЙ Input System
        bool isCtrlHeld = false;
        if (Keyboard.current != null)
        {
            isCtrlHeld = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed;
        }

        // 3. Вычисляем итоговый шаг
        float currentStep = _baseStep * (isCtrlHeld ? _ctrlMultiplier : 1f);

        // 4. Итоговое смещение в пикселях
        float finalScrollAmount = direction * currentStep;

        // 5. Передаем в абстрактный метод наследника
        ExecuteScroll(finalScrollAmount);
    }

    // Абстрактный метод для наследников
    protected abstract void ExecuteScroll(float scrollAmount);
}
