using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class Bed : MonoBehaviour, IInteractable, IFocusable
{
    [SerializeField] private Transform _cameraPoint;

    [Header("UI затемнение")]
    [SerializeField] private Image _fadeScreen;

    [Header("Настройки сна")]
    [SerializeField] private float _fadeTime = 2.5f;
    [SerializeField] private float _sleepTime = 3f;

    [SerializeField] private PlayerInteraction _playerInteraction;
    public Transform FocusPoint => _cameraPoint;

    private bool _isSleeping = false;
    public bool IsSleeping => _isSleeping;


    public void Interract()
    {
        if (_isSleeping) return;
        else
            StartCoroutine(SleepRoutine());
    }   

    private IEnumerator SleepRoutine()
    {
        _isSleeping = true;
        Debug.Log("Ложимся спать");

        if (_playerInteraction != null) _playerInteraction.SetBusy(true);

        float t = 0;

        while (t < 1f)
        {
            t += Time.deltaTime / _fadeTime;
            _fadeScreen.color = new Color(0, 0, 0, t);
            yield return null;
        }
        _fadeScreen.color = new Color(0, 0, 0, 1f);

        GameTimeManager.Instance.SkipTime(8f);

        Debug.Log("Спим");

        yield return new WaitForSeconds(_sleepTime);

        Debug.Log("Пробуждаемся");

        while (t > 0f)
        {
            t -= Time.deltaTime / _fadeTime;
            _fadeScreen.color = new Color(0, 0, 0, t);
            yield return null;
        }
        _fadeScreen.color = new Color(0, 0, 0, 0f);

        _isSleeping = false;
        Debug.Log("Проснулись");

        if (_playerInteraction != null)
        {
            _playerInteraction.ExitTransition();
        }
    }

    public void Focus()
    {

    }

    public void Unfocus()
    {

    }
}
