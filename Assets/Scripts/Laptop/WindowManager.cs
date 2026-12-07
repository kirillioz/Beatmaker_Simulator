using UnityEngine;

public class WindowManager : MonoBehaviour
{
    [SerializeField] private Laptop _laptop;
    [SerializeField] private SplashScreenController _splash;
    [SerializeField] private GameObject _rottenLoopsWindow;

    private void Start()
    {
        CloseAllWindows();
    }

    private void OpenRottenloops()
    {
        if (_rottenLoopsWindow != null)
        {
            _rottenLoopsWindow.SetActive(true);
        }
    }

    private void CloseAllWindows()
    {
        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (_splash != null)
        {
            _splash.OnSplashCompleted += OpenRottenloops;
        }

        if (_laptop != null)
        {
            _laptop.OnPoweredOff += CloseAllWindows;
        }
    }

    private void OnDisable()
    {
        if (_splash != null)
        {
            _splash.OnSplashCompleted -= OpenRottenloops;
        }

        if (_laptop != null)
        {
            _laptop.OnPoweredOff -= CloseAllWindows;
        }
    }
}
