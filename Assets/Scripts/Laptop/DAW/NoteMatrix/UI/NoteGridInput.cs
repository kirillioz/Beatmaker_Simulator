using UnityEngine;
using UnityEngine.EventSystems;

public class NoteGridInput : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler,
    IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    public NoteMatrixUI Editor { get; set; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        UIHintBus.ShowHint(this, "Ноты: клик, перетащить, тянуть край · Shift+колесо: зум");
    }

    public void OnPointerExit(PointerEventData eventData) => UIHintBus.ClearHint(this);
    private void OnDisable() => UIHintBus.ClearHint(this);

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.pointerCurrentRaycast.gameObject != null &&
            eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<UnityEngine.UI.Scrollbar>() != null) return;
        Editor?.HandleGridClick(eventData);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) Editor?.BeginNoteDrag(e);
    }
    public void OnDrag(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Middle) Editor?.PanGrid(e);
        else Editor?.DragNote(e);
    }
    public void OnEndDrag(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) Editor?.EndNoteDrag();
    }
}
