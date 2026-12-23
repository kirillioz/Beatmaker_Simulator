using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class UIHintTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private HintID _hintId;
    [SerializeField] private string _text;

    public void SetText(string text) => _text = text;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!string.IsNullOrEmpty(_text))
            UIHintBus.ShowHint(this, _text);
        else if (_hintId != HintID.None)
            UIHintBus.ShowHint(this, _hintId);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        UIHintBus.ClearHint(this);
    }

    private void OnDisable()
    {
        UIHintBus.ClearHint(this);
    }
}
