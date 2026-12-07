using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class SplashScreenController : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private RectTransform _transform;
    private Vector2 _defaultWindow;

    [Header("Настройки глича")]
    [SerializeField] private float _glitchChance = 0.4f;
    [SerializeField] private float _glitchForce = 8f;

    [SerializeField] private RectTransform _purpleLogo;
    [SerializeField] private RectTransform _cyanLogo;

    [SerializeField] private Slider _loadBar;

    [SerializeField] private Laptop _laptop;

    public event Action OnSplashStarted;
    public event Action OnSplashCompleted;


    private void Start()
    {
        if (_transform != null)
        {
            _defaultWindow = _transform.anchoredPosition;
            _transform.gameObject.SetActive(false);
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0f;
        }
    }

    private void OnEnable()
    {
        if (_laptop != null)
        {
            _laptop.OnPoweredOff += ResetSplash;
        }
    }

    private void OnDisable()
    {
        if (_laptop != null)
        {
            _laptop.OnPoweredOff -= ResetSplash;
        }
    }

    private IEnumerator GlitchEffectRoutine()
    {
        while (true)
        {
            if (Random.value <  _glitchChance)
            {
                float randomX = Random.Range(-_glitchForce, _glitchForce);
                float randomY = Random.Range(-_glitchForce * 0.2f, _glitchForce * 0.2f);

                _transform.anchoredPosition = _defaultWindow + new Vector2(randomX, randomY);

                float splitX = Random.Range(7f, 16f);
                float splitY = Random.Range(-2f, 2f);

                if (_purpleLogo != null) _purpleLogo.anchoredPosition = new Vector2(-splitX, -splitY);
                if (_cyanLogo != null) _cyanLogo.anchoredPosition = new Vector2(splitX, splitY);

                _canvasGroup.alpha = (Random.value < 0.2f) ? Random.Range(0.4f, 0.7f) : 1f;
            }
            else
            {
                _transform.anchoredPosition = _defaultWindow;

                if (_purpleLogo != null) _purpleLogo.anchoredPosition = Vector2.zero;
                if (_cyanLogo != null) _cyanLogo.anchoredPosition = Vector2.zero;

                _canvasGroup.alpha = 1f;
            }

            yield return new WaitForSeconds(Random.Range(0.03f, 0.08f));
        }
    }

    private IEnumerator LifecycleRoutine()
    {
        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed <= duration)
        {
            elapsed += Time.deltaTime;

            _canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);

            yield return null;
        }

        _canvasGroup.alpha = 1f;

        Coroutine glitch = StartCoroutine(GlitchEffectRoutine());

        float loadTime = 2.5f;
        float loadTimer = 0f;

        while (loadTimer < loadTime)
        {
            loadTimer += Time.deltaTime;
            _loadBar.value = loadTimer / loadTime;
            yield return null;
        }

        yield return new WaitForSeconds(0.3f);

        StopCoroutine(glitch);
        _transform.anchoredPosition = _defaultWindow;
        if (_purpleLogo != null) _purpleLogo.anchoredPosition = Vector2.zero;
        if (_cyanLogo != null) _cyanLogo.anchoredPosition = Vector2.zero;

        elapsed = 0f;

        while (elapsed <= duration)
        {
            elapsed += Time.deltaTime;

            _canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / duration);

            yield return null;
        }

        _canvasGroup.alpha = 0f;

        if (_transform != null)
        {
            _transform.gameObject.SetActive(false);
        }

        OnSplashCompleted?.Invoke();
    }

    public void Launch()
    {
        if (_transform != null)
        {
            _transform.gameObject.SetActive(true);
        }

        StartCoroutine(LifecycleRoutine());

        OnSplashStarted?.Invoke();

    }

    public void ResetSplash()
    {
        StopAllCoroutines();

        if (_transform != null)
        {
            _transform.anchoredPosition = _defaultWindow;
            _transform.gameObject.SetActive(false);
        }

        if (_purpleLogo != null) _purpleLogo.anchoredPosition = Vector2.zero;
        if (_cyanLogo != null) _cyanLogo.anchoredPosition = Vector2.zero;

        if (_loadBar != null) _loadBar.value = 0f; // Сбрасываем полоску на ноль
        if (_canvasGroup != null) _canvasGroup.alpha = 0f;
    }
}
