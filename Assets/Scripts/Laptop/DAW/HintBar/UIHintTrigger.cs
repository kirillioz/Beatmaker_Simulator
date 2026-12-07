using UnityEngine;
using UnityEngine.EventSystems;

public class UIHintTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private HintID _hintId;


    public void OnPointerEnter(PointerEventData eventData)
    {
        // Debug.Log($"Мышка наведена на {_hintId}");
        UIHintBus.ShowHint(_hintId);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        UIHintBus.ClearHint();
    }

    private void OnDisable()
    {
        UIHintBus.ClearHint();
    }
}
