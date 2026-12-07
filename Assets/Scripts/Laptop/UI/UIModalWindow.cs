using UnityEngine;

public class UIModalWindow : MonoBehaviour, ICloseable
{
    [SerializeField] private UIBackdrop _backdrop;

    private void OnEnable()
    {
        if (_backdrop != null) _backdrop.Show(this);
    }

    private void OnDisable()
    {
        if (_backdrop != null) _backdrop.Hide();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }
}
