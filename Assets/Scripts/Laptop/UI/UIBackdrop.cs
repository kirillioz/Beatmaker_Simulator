using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// нужно чтобы на каждом объекте висел Image, если его не будет скрипт не заработает, защита.
[RequireComponent(typeof(Image))]
public class UIBackdrop : MonoBehaviour, IPointerDownHandler
{
    private ICloseable _currentTarget;

    public void Show(ICloseable target)
    {
        _currentTarget = target;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        _currentTarget = null;
        gameObject.SetActive(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (_currentTarget != null)
        {
            _currentTarget.Close();
        }
        Hide();
    }
}
