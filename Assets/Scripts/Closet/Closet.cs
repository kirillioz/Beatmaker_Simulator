using UnityEngine;

public class Closet : MonoBehaviour, IInteractable, IFocusable
{
    [SerializeField] private Transform _cameraPoint;
    // [SerializeField] private GameObject _wardrobeUI;
    public Transform FocusPoint => _cameraPoint;

    public void Interract()
    {
        Debug.Log("Зашел в шкаф");
    }

    public void Focus()
    {
        GameTimeManager.Instance.SetTimeSpeed(1.0f);
    }

    public void Unfocus()
    {
        GameTimeManager.Instance.SetTimeSpeed(5.0f);
        Debug.Log("Отошли от шкафа");
    }
}
